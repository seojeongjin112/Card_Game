using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poker_Card
{
    // 홈의 대표 카드(프로토타입 .ace). 기본으로 조금 기울어 있고, 마우스를 따라 입체적으로 기울며 빛 한 점이 따라다닌다.
    // 누르면 카드 자리에서 링과 파편이 터진다. 위아래로 흔들리는 움직임은 화면 쪽이 위치로 따로 준다.
    public class UiAceCard : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler
    {
        // 프로토타입 값: transform: rotateY(x*22deg) rotateX(-y*18deg) rotate(-4deg), 빛은 흰색 45%에서 55% 지점까지 사라진다.
        [SerializeField] private float _tiltDegrees = 4f;
        [SerializeField] private float _tiltYDegrees = 22f;
        [SerializeField] private float _tiltXDegrees = 18f;
        [SerializeField] private float _returnSeconds = 0.25f;
        [SerializeField] private float _shineAlpha = 0.45f;
        [SerializeField] private float _shineSizeFactor = 1.2f;
        [SerializeField] private int _shineTextureSize = 128;
        [SerializeField, Range(0.1f, 1f)] private float _shineFalloff = 0.55f;
        [SerializeField] private Color _ringColor = new Color(1f, 0.88f, 0.54f, 1f);
        [SerializeField] private float _ringSize = 560f;
        [SerializeField] private float _ringSeconds = 0.6f;
        [SerializeField] private Color[] _burstColors = { new Color(1f, 0.88f, 0.54f, 1f), Color.white };
        [SerializeField] private int _burstCount = 30;
        [SerializeField] private float _burstSpeed = 267f;

        [Header("누르면 y축으로 돌기")]
        [SerializeField] private float _spinTurns = 1f;
        [SerializeField] private float _spinSeconds = 0.9f;
        [SerializeField] private float _spinPop = 0.12f;
        [SerializeField] private string _backSkinPath = "컴포넌트/효과덱_더미";
        [SerializeField] private string _backSkinLayer = "pile_배경";

        private Image _back;
        private float _spinClock = -1f;

        private RectTransform _rect;
        private Image _shine;
        private UiFxSpawner _spawner;
        private Quaternion _hoverRotation = Quaternion.identity;
        private float _hoverK;
        private bool _hovered;

        private static Sprite _shineSprite;

        public void Initialize(Image shine, UiFxSpawner spawner)
        {
            _rect = (RectTransform)transform;
            _shine = shine;
            _spawner = spawner;
            _shineSprite = _shineSprite != null ? _shineSprite : CreateShineSprite();
            _shine.sprite = _shineSprite;
            _shine.raycastTarget = false;
            float size = Mathf.Max(_rect.rect.width, _rect.rect.height) * _shineSizeFactor;
            _shine.rectTransform.sizeDelta = new Vector2(size, size);
            _shine.color = new Color(1f, 1f, 1f, 0f);
            Apply();
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, eventData.position, eventData.pressEventCamera, out Vector2 local);
            ApplyPointer(new Vector2(local.x / _rect.rect.width, local.y / _rect.rect.height), local);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
        }

        public bool IsSpinning => _spinClock >= 0f;

        public event Action Clicked;

        // 도는 중에 또 누르면 처음부터 다시 돌지 않게 무시한다.
        public void Spin()
        {
            if (IsSpinning)
            {
                return;
            }

            EnsureBack();
            _spinClock = 0f;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Spin();
            Clicked?.Invoke();
            if (_spawner == null)
            {
                return;
            }

            Vector2 center = _spawner.ToLocal(_rect);
            _spawner.Ring(center, _ringColor, _ringSize, _ringSeconds);
            _spawner.Burst(center, _burstColors, _burstCount, _burstSpeed);
        }

        // 카드 중심 기준 -0.5~0.5 위치(위가 +)를 받는다. 시험에서 직접 부를 수 있게 공개한다.
        public void ApplyPointer(Vector2 normalized, Vector2 local)
        {
            _hovered = true;

            // 가리키는 쪽이 눌려 들어가도록: 오른쪽을 가리키면 오른쪽이, 위를 가리키면 위쪽이 화면 안으로 들어간다.
            _hoverRotation = Quaternion.Euler(0f, -normalized.x * _tiltYDegrees, 0f) * Quaternion.Euler(normalized.y * _tiltXDegrees, 0f, 0f);
            _shine.rectTransform.anchoredPosition = local;
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float dt)
        {
            if (_spinClock >= 0f)
            {
                _spinClock += dt;
                if (_spinClock >= _spinSeconds)
                {
                    _spinClock = -1f;
                }
            }

            _hoverK = Mathf.MoveTowards(_hoverK, _hovered ? 1f : 0f, dt / _returnSeconds);
            Apply();
        }

        private void Apply()
        {
            var hover = Quaternion.Slerp(Quaternion.identity, _hoverRotation, _hoverK);
            float angle = 0f;
            float scale = 1f;
            if (_spinClock >= 0f)
            {
                float k = _spinClock / _spinSeconds;
                float eased = 1f - Mathf.Pow(1f - k, 3f);
                angle = 360f * _spinTurns * eased;
                scale = 1f + _spinPop * Mathf.Sin(k * Mathf.PI);
            }

            _rect.localRotation = hover * Quaternion.Euler(0f, angle, 0f) * Quaternion.Euler(0f, 0f, _tiltDegrees);
            _rect.localScale = Vector3.one * scale;

            // UI는 뒤에서 봐도 앞면 글자가 거울처럼 보이므로, 뒤를 향하는 동안에는 카드 뒷면 그림을 덮는다.
            if (_back != null)
            {
                _back.gameObject.SetActive(_spinClock >= 0f && Mathf.Cos(angle * Mathf.Deg2Rad) < 0f);
            }
            if (_shine != null)
            {
                _shine.color = new Color(1f, 1f, 1f, _shineAlpha * _hoverK);
            }
        }

        private void EnsureBack()
        {
            if (_back != null)
            {
                return;
            }

            var go = new GameObject("AceBack", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(_rect, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _back = go.AddComponent<Image>();
            _back.raycastTarget = false;
            var sprite = RuneUiKit.LoadBoxSprite(_backSkinPath, _backSkinLayer);
            if (sprite != null)
            {
                _back.sprite = sprite;
                _back.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }
            else
            {
                _back.color = new Color(0.1f, 0.12f, 0.2f, 1f);
            }

            go.SetActive(false);
        }

        // 가운데가 불투명하고 반지름의 일정 비율에서 투명해지는 원 그라디언트.
        private Sprite CreateShineSprite()
        {
            int size = _shineTextureSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x - half, y - half).magnitude / half;
                    float a = 1f - Mathf.Clamp01(d / _shineFalloff);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
