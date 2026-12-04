using Effect_Card;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 카드가 커지면서 y축으로 도는 발동 연출. 화면에 그대로 얹는 UI라 원근이 없으므로, 가로 폭을 cos으로 줄이고
    // 반 바퀴마다 앞면과 뒷면을 바꿔서 도는 것처럼 보이게 한다. 씬에 오브젝트를 두지 않으려고 코드로 만들고, 감독의 Tick이 돌린다.
    public class UiFxSpinCard : MonoBehaviour
    {
        [SerializeField] private float _startScale = 0.4f;
        [SerializeField] private float _spinPortion = 0.55f;
        [SerializeField] private float _bouncePortion = 0.15f;
        [SerializeField] private float _bounceScale = 1.08f;
        [SerializeField] private float _exitPortion = 0.2f;
        [SerializeField] private float _exitScale = 0.6f;
        [SerializeField] private float _glowSizeFactor = 1.9f;

        private RectTransform _card;
        private CanvasGroup _group;
        private EffectCardFace _face;
        private Image _back;
        private Image _glow;
        private Vector2 _from;
        private Vector2 _to;
        private float _targetScale;
        private float _turns;
        private float _duration;
        private Color _glowColor;
        private float _clock = -1f;

        public bool IsPlaying => _clock >= 0f;

        // 회전이 끝나 정면을 보기까지 걸리는 비율. 감독이 이때에 맞춰 효과를 터뜨린다.
        public float LandPortion => _spinPortion;

        public static UiFxSpinCard Create(RectTransform parent, Font font)
        {
            var go = new GameObject("SpinCard", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            var spin = go.AddComponent<UiFxSpinCard>();
            spin.Build(font);
            go.SetActive(false);
            return spin;
        }

        private void Build(Font font)
        {
            var root = (RectTransform)transform;
            _glow = AddImage("Glow", root);
            _glow.sprite = CreateGlowSprite();

            var cardGo = new GameObject("Card", typeof(RectTransform));
            cardGo.layer = gameObject.layer;
            cardGo.transform.SetParent(root, false);
            _card = (RectTransform)cardGo.transform;
            _card.sizeDelta = EffectCardFace.ArtSize;
            _group = cardGo.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            _face = EffectCardFace.Create(_card, font, EffectCardFace.ArtSize);
            _back = AddImage("Back", _card);
            _back.rectTransform.sizeDelta = EffectCardFace.ArtSize;
        }

        // fromWorld는 카드가 떠오르는 화면 위치(월드 좌표), to는 부모 기준 도착 위치다.
        public void Play(EffectCardData card, Vector3 fromWorld, Vector2 to, float targetScale, float turns, float duration,
            Sprite backSprite, Color glowColor)
        {
            var parent = (RectTransform)transform.parent;
            _from = parent.InverseTransformPoint(fromWorld);
            _to = to;
            _targetScale = targetScale;
            _turns = turns;
            _duration = duration;
            _glowColor = glowColor;
            _back.sprite = backSprite;
            _back.color = backSprite != null ? Color.white : new Color(0.1f, 0.12f, 0.2f, 1f);
            _face.Show(card, "액티브", "패시브", null, EffectCardFace.GetGradeColor(card.Grade), card.Grade == Core.EffectGrade.Epic ? "E" : "R");
            _glow.rectTransform.sizeDelta = EffectCardFace.ArtSize * _glowSizeFactor;

            _clock = 0f;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Apply();
        }

        public void Cancel()
        {
            _clock = -1f;
            gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (_clock < 0f)
            {
                return;
            }

            _clock += dt;
            if (_clock >= _duration)
            {
                Cancel();
                return;
            }

            Apply();
        }

        private void Apply()
        {
            float t = _clock / _duration;
            float spinK = Mathf.Clamp01(t / _spinPortion);
            float eased = 1f - Mathf.Pow(1f - spinK, 3f);
            ((RectTransform)transform).anchoredPosition = Vector2.Lerp(_from, _to, eased);

            // 정면(0도)에서 끝나도록 바퀴 수만큼의 각도를 감속하며 돈다.
            float angle = _turns * Mathf.PI * 2f * eased;
            float cos = Mathf.Cos(angle);
            bool front = cos >= 0f;
            _face.gameObject.SetActive(front);
            _back.gameObject.SetActive(!front);

            float scale = Mathf.Lerp(_startScale, _targetScale, eased);
            float bounceK = (t - _spinPortion) / _bouncePortion;
            if (bounceK > 0f && bounceK < 1f)
            {
                scale *= 1f + (_bounceScale - 1f) * Mathf.Sin(bounceK * Mathf.PI);
            }

            float exitK = Mathf.Clamp01((t - (1f - _exitPortion)) / _exitPortion);
            scale *= Mathf.Lerp(1f, _exitScale, exitK);
            _group.alpha = 1f - exitK;
            _card.localScale = new Vector3(scale * Mathf.Abs(cos), scale, 1f);

            // 후광은 카드가 정면을 보며 자리 잡는 순간 가장 밝다.
            float glowIn = Mathf.Clamp01((t - _spinPortion * 0.7f) / (_spinPortion * 0.3f));
            _glow.color = new Color(_glowColor.r, _glowColor.g, _glowColor.b, _glowColor.a * glowIn * (1f - exitK));
            _glow.rectTransform.localScale = Vector3.one * scale;
        }

        private static Image AddImage(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static Sprite CreateGlowSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            float center = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    float alpha = Mathf.Clamp01(1f - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
