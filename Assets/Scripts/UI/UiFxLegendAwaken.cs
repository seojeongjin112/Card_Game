using System;
using System.Collections.Generic;
using Effect_Card;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poker_Card
{
    // 전설 카드 "일러스트 각성" 연출. 화면이 어두워지며 카드가 가운데로 날아와 뒤집히고, 카드 속 일러스트가 화면 가득 커진 뒤
    // 이름이 한 글자씩 찍히고, 마지막에 그림이 조각나 터지면서 효과가 적용된다. 클릭하면 터지는 순간으로 건너뛴다.
    // 씬에 오브젝트를 두지 않으려고 감독이 코드로 만들고, 움직임은 감독의 Tick이 돌린다.
    public class UiFxLegendAwaken : MonoBehaviour, IPointerClickHandler
    {
        private sealed class Shard
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Start;
            public Vector2 Velocity;
            public float Spin;
        }

        [Header("시간 (처음 볼 때). 같은 카드를 다시 보면 Short 값으로 짧게 지나간다")]
        [SerializeField] private float _flySeconds = 0.45f;
        [SerializeField] private float _growSeconds = 0.35f;
        [SerializeField] private float _holdSeconds = 0.75f;
        [SerializeField] private float _shatterSeconds = 0.5f;
        [SerializeField] private float _shortGrowSeconds = 0.15f;
        [SerializeField] private float _shortHoldSeconds = 0.25f;
        [SerializeField] private float _shortShatterSeconds = 0.3f;

        [Header("모양")]
        [SerializeField] private float _dimAlpha = 0.86f;
        [SerializeField] private float _artWidth = 1150f;
        [SerializeField] private float _artZoomDuringHold = 1.07f;
        [SerializeField] private float _cardScale = 1.25f;
        [SerializeField] private float _raySize = 2400f;
        [SerializeField] private float _rayTurnSeconds = 8f;
        [SerializeField] private Color _rayColor = new Color(1f, 0.82f, 0.25f, 0.38f);
        [SerializeField] private Color _frameColor = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private Color _nameColor = new Color(1f, 0.9f, 0.55f, 1f);
        [SerializeField] private Color _outlineColor = new Color(0.12f, 0.05f, 0f, 1f);
        [SerializeField] private int _nameFontSize = 130;
        [SerializeField] private int _labelFontSize = 44;
        [SerializeField] private float _letterStagger = 0.08f;
        [SerializeField] private float _letterSeconds = 0.18f;
        [SerializeField] private float _letterStartScale = 2.6f;
        [SerializeField] private int _shardColumns = 7;
        [SerializeField] private int _shardRows = 5;
        [SerializeField] private float _shardSpeed = 1500f;
        [SerializeField] private float _shardGravity = 1400f;

        // 새 카드 그림(816x1104) 안에서 일러스트가 있는 자리. 아래쪽이 원점인 텍스처 좌표다.
        [SerializeField] private Rect _illustrationPx = new Rect(70f, 342f, 660f, 436f);

        private Font _font;
        private CanvasGroup _group;
        private Image _dim;
        private RectTransform _rays;
        private Image _rayImage;
        private RectTransform _artRoot;
        private Image _artFrame;
        private Image _art;
        private EffectCardFace _face;
        private RectTransform _cardRoot;
        private Text _label;
        private RectTransform _nameRoot;
        private readonly List<Text> _letters = new List<Text>();
        private readonly List<Shard> _shards = new List<Shard>();
        private readonly List<Sprite> _createdSprites = new List<Sprite>();

        private Sprite _cardSprite;
        private Vector2 _artSize;
        private Vector2 _from;
        private float _clock = -1f;
        private float _fly;
        private float _grow;
        private float _hold;
        private float _shatter;
        private bool _impactDone;
        private Action _onImpact;

        public bool IsPlaying => _clock >= 0f;

        // 그림이 터지는 순간 한 번 알린다. 감독이 번쩍임·흔들림·파편을 같이 터뜨린다.
        public event Action Impacted;

        public static UiFxLegendAwaken Create(RectTransform parent, Font font)
        {
            var go = new GameObject("LegendAwaken", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var awaken = go.AddComponent<UiFxLegendAwaken>();
            awaken._font = font;
            awaken.Build();
            go.SetActive(false);
            return awaken;
        }

        public float GetDuration(bool shortForm)
        {
            return shortForm ? _shortGrowSeconds + _shortHoldSeconds + _shortShatterSeconds
                : _flySeconds + _growSeconds + _holdSeconds + _shatterSeconds;
        }

        // from은 카드가 날아오기 시작하는 화면 위치(월드 좌표)다. onImpact는 그림이 터지는 순간에 부른다.
        public void Play(EffectCardData card, Vector3 from, string label, bool shortForm, Action onImpact)
        {
            // 앞 연출이 끝나기 전에 다시 불리면 앞의 효과가 사라지지 않도록 먼저 적용한다.
            if (IsPlaying)
            {
                FireImpact();
            }

            Clear();
            _from = ((RectTransform)transform).InverseTransformPoint(from);
            _onImpact = onImpact;
            _impactDone = false;
            _fly = shortForm ? 0f : _flySeconds;
            _grow = shortForm ? _shortGrowSeconds : _growSeconds;
            _hold = shortForm ? _shortHoldSeconds : _holdSeconds;
            _shatter = shortForm ? _shortShatterSeconds : _shatterSeconds;
            _label.text = label;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            _face.Show(card, "액티브", "패시브", null, EffectCardFace.GetGradeColor(card.Grade), "L");
            _cardSprite = EffectCardFace.LoadFullArt(card);
            PrepareArt();
            BuildLetters(card.DisplayName);

            _clock = 0f;
            Apply();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Skip();
        }

        public void Skip()
        {
            if (IsPlaying && _clock < _fly + _grow + _hold)
            {
                _clock = _fly + _grow + _hold;
                Apply();
            }
        }

        public void Tick(float dt)
        {
            if (_clock < 0f)
            {
                return;
            }

            _clock += dt;
            Apply();
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            _group = gameObject.AddComponent<CanvasGroup>();
            _dim = gameObject.AddComponent<Image>();
            _dim.color = Color.clear;

            _rays = AddRect("Rays", root, Vector2.zero, new Vector2(_raySize, _raySize));
            _rayImage = _rays.gameObject.AddComponent<Image>();
            _rayImage.sprite = CreateRaySprite();
            _rayImage.raycastTarget = false;

            _artRoot = AddRect("ArtRoot", root, Vector2.zero, Vector2.zero);
            _artFrame = AddRect("ArtFrame", _artRoot, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            _artFrame.color = _frameColor;
            _artFrame.raycastTarget = false;
            _art = AddRect("Art", _artRoot, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            _art.raycastTarget = false;

            _cardRoot = AddRect("CardRoot", root, Vector2.zero, Vector2.zero);
            _face = EffectCardFace.Create(_cardRoot, _font, EffectCardFace.ArtSize);

            _label = AddText("Label", root, new Vector2(0f, 440f), _labelFontSize, _frameColor);
            _nameRoot = AddRect("Name", root, new Vector2(0f, -400f), Vector2.zero);
        }

        // 새 그림이 있으면 일러스트 부분만 잘라 크게 쓰고, 없으면 카드 얼굴 자체를 크게 보여 준다.
        private void PrepareArt()
        {
            bool hasArt = _cardSprite != null;
            _artRoot.gameObject.SetActive(hasArt);
            if (!hasArt)
            {
                _artSize = Vector2.zero;
                return;
            }

            _art.sprite = CreateSlice(_illustrationPx);
            _artSize = new Vector2(_artWidth, _artWidth * _illustrationPx.height / _illustrationPx.width);
            _art.rectTransform.sizeDelta = _artSize;
            _artFrame.rectTransform.sizeDelta = _artSize + new Vector2(24f, 24f);
        }

        private Sprite CreateSlice(Rect pixels)
        {
            var sprite = Sprite.Create(_cardSprite.texture, pixels, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            _createdSprites.Add(sprite);
            return sprite;
        }

        private void BuildLetters(string word)
        {
            float width = _nameFontSize * 1.05f;
            float startX = -(word.Length - 1) * width * 0.5f;
            for (int i = 0; i < word.Length; i++)
            {
                var text = AddText("Letter" + i, _nameRoot, new Vector2(startX + i * width, 0f), _nameFontSize, _nameColor);
                text.text = word[i].ToString();
                var outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = _outlineColor;
                outline.effectDistance = new Vector2(6f, 6f);
                _letters.Add(text);
            }
        }

        private void Apply()
        {
            float growEnd = _fly + _grow;
            float holdEnd = growEnd + _hold;
            float end = holdEnd + _shatter;
            if (_clock >= end)
            {
                Finish();
                return;
            }

            float fadeOut = _clock <= holdEnd ? 1f : 1f - Mathf.Clamp01((_clock - holdEnd) / _shatter);
            float fadeIn = Mathf.Clamp01(_clock / 0.15f);
            _dim.color = new Color(0f, 0f, 0f, _dimAlpha * fadeIn * fadeOut);
            _group.blocksRaycasts = _clock < holdEnd;

            _rays.localRotation = Quaternion.Euler(0f, 0f, -_clock / _rayTurnSeconds * 360f);
            float rayIn = Mathf.Clamp01((_clock - _fly) / Mathf.Max(0.01f, _grow));
            _rayImage.color = new Color(_rayColor.r, _rayColor.g, _rayColor.b, _rayColor.a * rayIn * fadeOut);

            ApplyCard(growEnd);
            ApplyArt(growEnd, holdEnd);

            _label.color = new Color(_frameColor.r, _frameColor.g, _frameColor.b, Mathf.Clamp01((_clock - _fly) / 0.2f) * fadeOut);
            ApplyLetters(growEnd, fadeOut);

            if (_clock >= holdEnd)
            {
                if (!_impactDone)
                {
                    BuildShards();
                    FireImpact();
                }

                ApplyShards(_clock - holdEnd);
            }
        }

        // 카드는 출발 위치에서 가운데로 날아오며 두 번 뒤집힌다. 그림이 커지기 시작하면 빠르게 사라진다.
        private void ApplyCard(float growEnd)
        {
            bool hasArt = _cardSprite != null;
            float k = _fly > 0f ? Mathf.Clamp01(_clock / _fly) : 1f;
            float eased = 1f - Mathf.Pow(1f - k, 3f);
            _cardRoot.anchoredPosition = Vector2.Lerp(_from, Vector2.zero, eased);

            float flip = Mathf.Abs(Mathf.Cos(eased * Mathf.PI * 2f));
            float scale = Mathf.Lerp(0.4f, _cardScale, eased);
            float visible = 1f;
            if (hasArt && _clock > _fly)
            {
                visible = 1f - Mathf.Clamp01((_clock - _fly) / (_grow * 0.6f));
                scale *= 1f + (1f - visible) * 0.6f;
            }

            if (!hasArt && _clock > growEnd + _hold)
            {
                visible = 0f;
            }

            _cardRoot.localScale = new Vector3(scale * flip, scale, 1f);
            _cardRoot.gameObject.SetActive(visible > 0.01f && (_fly > 0f || !hasArt));
        }

        private void ApplyArt(float growEnd, float holdEnd)
        {
            if (_cardSprite == null)
            {
                return;
            }

            bool shown = _clock >= _fly && _clock < holdEnd;
            _artRoot.gameObject.SetActive(shown);
            if (!shown)
            {
                return;
            }

            float k = Mathf.Clamp01((_clock - _fly) / Mathf.Max(0.01f, _grow));
            float scale = Mathf.LerpUnclamped(0.18f, 1f, UiEase.CubicBezier(0.2f, 1.4f, 0.4f, 1f, k));
            if (_clock > growEnd)
            {
                scale *= Mathf.Lerp(1f, _artZoomDuringHold, (_clock - growEnd) / Mathf.Max(0.01f, _hold));
            }

            _artRoot.localScale = Vector3.one * scale;
        }

        // 이름은 그림이 다 커질 즈음부터 한 글자씩 크게 내려찍힌다.
        private void ApplyLetters(float growEnd, float fadeOut)
        {
            float start = growEnd - _grow * 0.4f;
            for (int i = 0; i < _letters.Count; i++)
            {
                float k = Mathf.Clamp01((_clock - start - i * _letterStagger) / _letterSeconds);
                _letters[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(_letterStartScale, 1f, k * k);
                var color = _nameColor;
                color.a = (k > 0f ? Mathf.Clamp01(k * 2f) : 0f) * fadeOut;
                _letters[i].color = color;
            }
        }

        // 커진 그림을 격자 조각으로 잘라 바깥으로 날린다.
        private void BuildShards()
        {
            if (_cardSprite == null)
            {
                return;
            }

            var size = _artSize * _artZoomDuringHold;
            var cell = new Vector2(size.x / _shardColumns, size.y / _shardRows);
            for (int y = 0; y < _shardRows; y++)
            {
                for (int x = 0; x < _shardColumns; x++)
                {
                    var pixels = new Rect(_illustrationPx.x + _illustrationPx.width * x / _shardColumns,
                        _illustrationPx.y + _illustrationPx.height * y / _shardRows,
                        _illustrationPx.width / _shardColumns, _illustrationPx.height / _shardRows);
                    var position = new Vector2(-size.x / 2f + cell.x * (x + 0.5f), -size.y / 2f + cell.y * (y + 0.5f));
                    var rect = AddRect("Shard", (RectTransform)transform, position, cell);
                    var image = rect.gameObject.AddComponent<Image>();
                    image.sprite = CreateSlice(pixels);
                    image.raycastTarget = false;
                    var direction = (position + UnityEngine.Random.insideUnitCircle * cell.x * 0.5f).normalized;
                    _shards.Add(new Shard
                    {
                        Rect = rect,
                        Image = image,
                        Start = position,
                        Velocity = direction * _shardSpeed * UnityEngine.Random.Range(0.5f, 1.2f),
                        Spin = UnityEngine.Random.Range(-540f, 540f)
                    });
                }
            }
        }

        private void ApplyShards(float age)
        {
            float alpha = 1f - Mathf.Clamp01(age / _shatter);
            foreach (var shard in _shards)
            {
                shard.Rect.anchoredPosition = shard.Start + shard.Velocity * age + Vector2.down * (_shardGravity * age * age * 0.5f);
                shard.Rect.localRotation = Quaternion.Euler(0f, 0f, shard.Spin * age);
                shard.Image.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        private void FireImpact()
        {
            if (_impactDone)
            {
                return;
            }

            _impactDone = true;
            Impacted?.Invoke();
            var action = _onImpact;
            _onImpact = null;
            action?.Invoke();
        }

        private void Finish()
        {
            FireImpact();
            _clock = -1f;
            Clear();
            gameObject.SetActive(false);
        }

        // 연출 중간에 꺼지면(새 라운드 등) 남은 조각과 글자를 지운다. 효과 적용은 부르는 쪽이 이미 끝냈거나 필요 없는 경우다.
        public void Cancel()
        {
            if (!IsPlaying)
            {
                return;
            }

            _onImpact = null;
            _clock = -1f;
            Clear();
            gameObject.SetActive(false);
        }

        private void Clear()
        {
            foreach (var letter in _letters)
            {
                Destroy(letter.gameObject);
            }

            foreach (var shard in _shards)
            {
                Destroy(shard.Rect.gameObject);
            }

            foreach (var sprite in _createdSprites)
            {
                Destroy(sprite);
            }

            _letters.Clear();
            _shards.Clear();
            _createdSprites.Clear();
        }

        private static RectTransform AddRect(string name, RectTransform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private Text AddText(string name, RectTransform parent, Vector2 position, int fontSize, Color color)
        {
            var rect = AddRect(name, parent, position, new Vector2(fontSize * 12f, fontSize * 1.5f));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static Sprite CreateRaySprite()
        {
            const int size = 512;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float angle = Mathf.Repeat(Mathf.Atan2(y - center, x - center) * Mathf.Rad2Deg, 360f);
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    float alpha = angle % 20f < 8f ? 1f - Mathf.InverseLerp(0.35f, 1f, distance) : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
