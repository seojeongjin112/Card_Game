using System;
using Effect_Card;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 프로토타입 flyCard: 쓴 효과카드의 복제가 가운데 상자로 날아가 커지고, "효과 발동!"과 사용 순번을 띄운 뒤 제자리로 돌아온다.
    // 수치는 프로토타입 손패 카드(126px 폭) 기준 px이고 날아가는 카드 크기에 맞춰 늘린다.
    public class UiFxCardFly : MonoBehaviour
    {
        [SerializeField] private float _flyOutSeconds = 0.42f;
        [SerializeField] private Vector4 _flyOutEase = new Vector4(0.2f, 0.9f, 0.3f, 1.2f);
        [SerializeField] private float _holdSeconds = 0.65f;
        [SerializeField] private float _flyBackSeconds = 0.36f;
        [SerializeField] private Vector4 _flyBackEase = new Vector4(0.42f, 0f, 1f, 1f);
        [SerializeField] private float _targetScale = 1.55f;
        [SerializeField] private float _targetTiltDeg = 3f;
        [SerializeField, Range(0f, 1f)] private float _endAlpha = 0.2f;
        [SerializeField] private float _protoCardWidth = 126f;

        [Header("날아가는 카드 테두리 (box-shadow: 0 0 0 4px gold, 10px 10px 0 rgba(0,0,0,.4))")]
        [SerializeField] private Color _ringColor = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private float _ringCss = 4f;
        [SerializeField] private Color _dropShadowColor = new Color(0f, 0f, 0f, 0.4f);
        [SerializeField] private float _dropShadowCss = 10f;

        [Header("도착 순간 밝게 번쩍임 (brightness 2.2 → 1, 0.4초)")]
        [SerializeField] private float _brightSeconds = 0.4f;
        [SerializeField, Range(0f, 1f)] private float _brightAlpha = 0.55f;

        [Header("효과 발동 배지 (fx-badge: 위 36px, 금색 18px 글자 + 오른쪽 위 60px 순번)")]
        [SerializeField] private string _badgeText = "효과 발동!";
        [SerializeField] private float _badgeTopCss = 36f;
        [SerializeField] private float _badgeFontCss = 18f;
        [SerializeField] private Color _badgeColor = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private Color _badgeShadowColor = new Color(0.353f, 0.227f, 0f, 1f);
        [SerializeField] private float _badgeShadowCss = 2f;
        [SerializeField] private float _badgePopSeconds = 0.4f;
        [SerializeField] private Vector4 _badgePopEase = new Vector4(0.2f, 1.6f, 0.4f, 1f);
        [SerializeField] private float _orderFontCss = 60f;
        [SerializeField] private float _orderRightCss = 24f;
        [SerializeField] private float _orderTopCss = 2f;
        [SerializeField] private Color _orderColor = Color.white;
        [SerializeField] private Color _orderStrokeColor = new Color(0.067f, 0.067f, 0.067f, 1f);
        [SerializeField] private float _orderStrokeCss = 3f;
        [SerializeField] private Color _orderShadowColor = new Color(1f, 0.353f, 0.235f, 1f);
        [SerializeField] private float _orderShadowCss = 4f;
        [SerializeField] private float _orderPopDelay = 0.1f;
        [SerializeField] private float _orderPopSeconds = 0.45f;
        [SerializeField] private Vector4 _orderPopEase = new Vector4(0.2f, 1.8f, 0.4f, 1f);

        [SerializeField] private string _activeLabel = "액티브";
        [SerializeField] private string _passiveLabel = "패시브";
        [SerializeField] private string[] _gradeLetters = { "C", "R", "E", "L" };

        private RectTransform _layer;
        private Font _font;
        private RectTransform _card;
        private CanvasGroup _group;
        private EffectCardFace _face;
        private Image _bright;
        private Text _badge;
        private Text _order;
        private Outline _ring;
        private Shadow _dropShadow;
        private EffectCardSlotView _source;
        private Action _onArrive;
        private Vector2 _from;
        private Vector2 _to;
        private float _age = -1f;
        private bool _arrived;

        // 총 걸리는 시간. 다음 연출을 이 뒤에 이어 붙일 때 쓴다.
        public float Duration => _flyOutSeconds + _holdSeconds + _flyBackSeconds;
        public float ArriveSeconds => _flyOutSeconds;

        public static UiFxCardFly Create(RectTransform layer, Font font)
        {
            var go = new GameObject("CardFly", typeof(RectTransform));
            go.layer = layer.gameObject.layer;
            go.transform.SetParent(layer, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var fly = go.AddComponent<UiFxCardFly>();
            fly._layer = rect;
            fly._font = font;
            return fly;
        }

        // source 자리의 카드가 target 가운데로 날아간다. 도착하는 순간 onArrive를 부른다(가운데 링·번쩍임은 부르는 쪽이 터뜨린다).
        public void Play(EffectCardData card, EffectCardSlotView source, RectTransform target, int order, Action onArrive)
        {
            Finish();
            var from = (RectTransform)source.transform;
            EnsureCard();

            // 프로토타입 복제는 기울기 없이 카드 원래 크기로 시작한다(호버로 커진 배율은 빼고 잰다).
            float parentRatio = from.parent.lossyScale.x / Mathf.Max(0.0001f, _layer.lossyScale.x);
            var size = from.rect.size * parentRatio;
            _card.sizeDelta = size;
            float artScale = size.x / EffectCardFace.ArtSize.x;
            ((RectTransform)_face.transform).localScale = new Vector3(artScale, artScale, 1f);

            _face.Show(card, _activeLabel, _passiveLabel, null, EffectCardFace.GetGradeColor(card.Grade), _gradeLetters[(int)card.Grade]);
            _card.localScale = Vector3.one;
            _card.localRotation = Quaternion.identity;
            StyleFrame(size.x / _protoCardWidth);

            float k = size.x / _protoCardWidth;
            LayoutBadge(size, k);
            _badge.text = _badgeText;
            _order.text = order.ToString();

            _from = ToLocal(from);
            _to = ToLocal(target);
            _source = source;
            _source.SetGhost(true);
            _onArrive = onArrive;
            _arrived = false;
            _age = 0f;
            _card.gameObject.SetActive(true);
            _card.SetAsLastSibling();
            Tick(0f);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        // 테스트가 시간을 직접 넘길 수 있게 연다.
        public void Tick(float dt)
        {
            if (_age < 0f)
            {
                return;
            }

            _age += dt;
            float backStart = _flyOutSeconds + _holdSeconds;
            if (_age < _flyOutSeconds)
            {
                float e = UiEase.CubicBezier(_flyOutEase.x, _flyOutEase.y, _flyOutEase.z, _flyOutEase.w, _age / _flyOutSeconds);
                Pose(e, 1f);
                SetBadge(-1f);
                return;
            }

            if (!_arrived)
            {
                _arrived = true;
                _onArrive?.Invoke();
            }

            float since = _age - _flyOutSeconds;
            SetBadge(since);
            _bright.color = new Color(1f, 1f, 1f, _brightAlpha * (1f - Mathf.Clamp01(since / _brightSeconds)));
            if (_age < backStart)
            {
                Pose(1f, 1f);
                return;
            }

            float back = Mathf.Clamp01((_age - backStart) / _flyBackSeconds);
            float eb = UiEase.CubicBezier(_flyBackEase.x, _flyBackEase.y, _flyBackEase.z, _flyBackEase.w, back);
            Pose(1f - eb, Mathf.Lerp(1f, _endAlpha, eb));
            if (back >= 1f)
            {
                Finish();
            }
        }

        // 0이면 원래 자리, 1이면 가운데에서 1.55배·살짝 기운 모습.
        private void Pose(float t, float alpha)
        {
            _card.anchoredPosition = Vector2.LerpUnclamped(_from, _to, t);
            _card.localScale = Vector3.one * Mathf.LerpUnclamped(1f, _targetScale, t);
            _card.localRotation = Quaternion.Euler(0f, 0f, _targetTiltDeg * t);
            _group.alpha = alpha;
        }

        private void SetBadge(float since)
        {
            bool show = since >= 0f;
            _badge.gameObject.SetActive(show);
            _order.gameObject.SetActive(show && since >= _orderPopDelay);
            if (!show)
            {
                return;
            }

            float badgeK = UiEase.CubicBezier(_badgePopEase.x, _badgePopEase.y, _badgePopEase.z, _badgePopEase.w, Mathf.Clamp01(since / _badgePopSeconds));
            _badge.rectTransform.localScale = Vector3.one * badgeK;
            float orderT = Mathf.Clamp01((since - _orderPopDelay) / _orderPopSeconds);
            float orderK = UiEase.CubicBezier(_orderPopEase.x, _orderPopEase.y, _orderPopEase.z, _orderPopEase.w, orderT);
            _order.rectTransform.localScale = Vector3.one * orderK;
        }

        private void Finish()
        {
            if (_source != null)
            {
                _source.SetGhost(false);
                _source = null;
            }

            _age = -1f;
            if (_card != null)
            {
                _card.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            Finish();
        }

        private Vector2 ToLocal(RectTransform target)
        {
            Vector3 world = target.TransformPoint(target.rect.center);
            return _layer.InverseTransformPoint(world);
        }

        private void EnsureCard()
        {
            if (_card != null)
            {
                return;
            }

            var go = new GameObject("FlyingCard", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(_layer, false);
            _card = (RectTransform)go.transform;
            _card.anchorMin = _card.anchorMax = _card.pivot = new Vector2(0.5f, 0.5f);
            _group = go.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            _face = EffectCardFace.Create(_card, _font, EffectCardFace.ArtSize);
            var faceRect = (RectTransform)_face.transform;
            faceRect.anchorMin = faceRect.anchorMax = faceRect.pivot = new Vector2(0.5f, 0.5f);
            faceRect.anchoredPosition = Vector2.zero;

            _badge = AddText("Badge", _badgeColor);
            _badge.gameObject.AddComponent<Shadow>().effectColor = _badgeShadowColor;
            _order = AddText("Order", _orderColor);
            _order.gameObject.AddComponent<Outline>().effectColor = _orderStrokeColor;
            _order.gameObject.AddComponent<Shadow>().effectColor = _orderShadowColor;
            _order.alignment = TextAnchor.UpperRight;
        }

        // 카드 그림이 Show마다 새로 만들어질 수 있어 테두리·번쩍임은 매번 바탕 겹에 다시 붙인다. cardK는 날아가는 카드 좌표의 css 1px 크기다.
        private void StyleFrame(float cardK)
        {
            var frame = _face.FrameGraphic as Image;
            if (frame == null)
            {
                return;
            }

            // 바탕 겹은 카드 그림 무대 안에서 다시 줄어 있으므로 그 배율만큼 두께를 키워 화면에서 같은 두께가 되게 한다.
            float k = cardK * _card.lossyScale.x / Mathf.Max(0.0001f, frame.transform.lossyScale.x);
            _ring = frame.GetComponent<Outline>();
            if (_ring == null)
            {
                _ring = frame.gameObject.AddComponent<Outline>();
            }

            _ring.effectColor = _ringColor;
            _ring.effectDistance = new Vector2(_ringCss * k, _ringCss * k);
            _dropShadow = null;
            foreach (var shadow in frame.GetComponents<Shadow>())
            {
                if (!(shadow is Outline))
                {
                    _dropShadow = shadow;
                }
            }

            if (_dropShadow == null)
            {
                _dropShadow = frame.gameObject.AddComponent<Shadow>();
            }

            _dropShadow.effectColor = _dropShadowColor;
            _dropShadow.effectDistance = new Vector2(_dropShadowCss * k, -_dropShadowCss * k);

            var brightTransform = frame.transform.Find("Bright");
            _bright = brightTransform != null ? brightTransform.GetComponent<Image>() : null;
            if (_bright == null)
            {
                _bright = UiBuild.AddImage("Bright", frame.rectTransform, Color.clear);
                _bright.sprite = frame.sprite;
                _bright.type = frame.type;
                _bright.raycastTarget = false;
                var rect = _bright.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }

            _bright.color = Color.clear;
        }

        private void LayoutBadge(Vector2 size, float k)
        {
            var badgeRect = _badge.rectTransform;
            badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(0.5f, 1f);
            badgeRect.pivot = new Vector2(0.5f, 0f);
            _badge.fontSize = Mathf.RoundToInt(_badgeFontCss * k);
            badgeRect.sizeDelta = new Vector2(size.x * 2f, _badgeFontCss * k * 1.5f);
            badgeRect.anchoredPosition = new Vector2(0f, _badgeTopCss * k - badgeRect.sizeDelta.y);
            _badge.GetComponent<Shadow>().effectDistance = new Vector2(_badgeShadowCss * k, -_badgeShadowCss * k);

            var orderRect = _order.rectTransform;
            orderRect.anchorMin = orderRect.anchorMax = orderRect.pivot = new Vector2(1f, 1f);
            _order.fontSize = Mathf.RoundToInt(_orderFontCss * k);
            orderRect.sizeDelta = new Vector2(_orderFontCss * k * 2f, _orderFontCss * k * 1.2f);
            orderRect.anchoredPosition = new Vector2(_orderRightCss * k, (_badgeTopCss - _orderTopCss) * k);
            _order.GetComponent<Outline>().effectDistance = new Vector2(_orderStrokeCss * k, _orderStrokeCss * k);
            var shadows = _order.GetComponents<Shadow>();
            foreach (var shadow in shadows)
            {
                if (!(shadow is Outline))
                {
                    shadow.effectDistance = new Vector2(_orderShadowCss * k, -_orderShadowCss * k);
                }
            }
        }

        private Text AddText(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(_card, false);
            var text = go.AddComponent<Text>();
            text.font = _font;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }
    }
}
