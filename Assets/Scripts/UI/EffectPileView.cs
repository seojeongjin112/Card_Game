using Effect_Card;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 효과 덱에 남은 카드 수를 보여 주는 더미. 드래프트로 뽑을 카드가 얼마나 남았는지 알려 준다.
    public class EffectPileView : MonoBehaviour
    {
        [SerializeField] private Text _text;
        [SerializeField] private string _format = "효과 덱\n{0}장";

        [Header("RuneUI 그림 (카드 뒷면 더미 + 글자 뒤 남색 바탕)")]
        [SerializeField] private string _skinPath = "컴포넌트/효과덱_더미";
        [SerializeField] private string _pileLayer = "pile_배경";
        [SerializeField] private string _badgeLayer = "poolN_num_배경";

        // 프로토타입 CSS: 3px 3px rgb(8,32,25), 6px 6px rgb(6,24,18) 두 겹 그림자로 카드가 쌓인 것처럼 보인다(1440 기준).
        [SerializeField] private float _firstShadowCss = 3f;
        [SerializeField] private Color _firstShadowColor = new Color(0.031f, 0.125f, 0.098f, 1f);
        [SerializeField] private float _secondShadowCss = 6f;
        [SerializeField] private Color _secondShadowColor = new Color(0.024f, 0.094f, 0.071f, 1f);
        [SerializeField] private Vector2 _badgePadding = new Vector2(16f, 8f);

        [Header("남은 장수 숫자 그림 (RuneUI 숫자·문자세트)")]
        [SerializeField] private string _countDigitSet = "효과덱_남은장수";
        [SerializeField] private string _labelText = "효과 덱";
        [SerializeField] private string _labelBadgeLayer = "span_배경";

        // 에셋(70x96)에서 "효과 덱" 글자와 숫자의 세로 중심이 카드 위에서 차지하는 비율.
        [SerializeField] private float _labelCenterFromTop = 0.34f;
        [SerializeField] private float _countCenterFromTop = 0.58f;
        [SerializeField] private float _glyphPaddingCss = 8f;

        private EffectBattleCoordinator _coordinator;
        private RectTransform _badge;
        private RectTransform _countBadge;
        private RectTransform _countDigits;
        private bool _useDigits;

        private void Awake()
        {
            var image = GetComponent<Image>();
            var pile = RuneUiKit.LoadBoxSprite(_skinPath, _pileLayer);
            if (image == null || pile == null)
            {
                return;
            }

            image.sprite = pile;
            image.type = pile.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            AddShadow(_firstShadowCss, _firstShadowColor);
            AddShadow(_secondShadowCss, _secondShadowColor);

            _useDigits = RuneUiKit.HasCharset(_countDigitSet);
            if (_useDigits)
            {
                BuildDigitLayout();
                return;
            }

            // 흰 글자가 카드 뒷면 무늬 위에서도 읽히도록 글자 바로 뒤에 반투명 남색 바탕을 깐다.
            var badgeSprite = RuneUiKit.LoadBoxSprite(_skinPath, _badgeLayer);
            if (badgeSprite != null)
            {
                _badge = AddBadge("Badge", badgeSprite, new Vector2(0.5f, 0.5f));
                _badge.anchoredPosition = _text.rectTransform.anchoredPosition;
            }
        }

        // 프로토타입처럼 위에는 "효과 덱" 글자, 가운데에는 큰 숫자를 각각 남색 바탕 위에 놓는다.
        private void BuildDigitLayout()
        {
            var labelAnchor = new Vector2(0.5f, 1f - _labelCenterFromTop);
            var text = _text.rectTransform;
            text.anchorMin = text.anchorMax = labelAnchor;
            text.pivot = new Vector2(0.5f, 0.5f);
            text.anchoredPosition = Vector2.zero;
            text.sizeDelta = new Vector2(((RectTransform)transform).rect.width, _text.fontSize * 1.5f);
            _text.alignment = TextAnchor.MiddleCenter;

            var labelSprite = RuneUiKit.LoadBoxSprite(_skinPath, _labelBadgeLayer);
            if (labelSprite != null)
            {
                _badge = AddBadge("LabelBadge", labelSprite, labelAnchor);
            }

            var countSprite = RuneUiKit.LoadBoxSprite(_skinPath, _badgeLayer);
            _countBadge = AddBadge("CountBadge", countSprite, new Vector2(0.5f, 1f - _countCenterFromTop));

            var go = new GameObject("CountDigits", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(_countBadge, false);
            _countDigits = (RectTransform)go.transform;
            _countDigits.anchorMin = _countDigits.anchorMax = _countDigits.pivot = new Vector2(0.5f, 0.5f);
            _countDigits.sizeDelta = Vector2.zero;
        }

        private RectTransform AddBadge(string name, Sprite sprite, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.SetSiblingIndex(_text.transform.GetSiblingIndex());
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = sprite != null ? Color.white : Color.clear;
            image.raycastTarget = false;
            return rect;
        }

        private void AddShadow(float css, Color color)
        {
            var shadow = gameObject.AddComponent<Shadow>();
            float distance = css * RuneUiKit.Scale;
            shadow.effectDistance = new Vector2(distance, -distance);
            shadow.effectColor = color;
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        // BattleController가 조정자를 만든 뒤에 한 번 연결해 준다.
        public void Bind(EffectBattleCoordinator coordinator)
        {
            Unsubscribe();
            _coordinator = coordinator;
            if (isActiveAndEnabled)
            {
                Subscribe();
            }

            Refresh();
        }

        // Bind와 OnEnable 중 무엇이 먼저 불려도 한 번만 구독되도록 먼저 해제하고 구독한다.
        private void Subscribe()
        {
            if (_coordinator != null)
            {
                _coordinator.Changed -= Refresh;
                _coordinator.Changed += Refresh;
            }
        }

        private void Unsubscribe()
        {
            if (_coordinator != null)
            {
                _coordinator.Changed -= Refresh;
            }
        }

        private void Refresh()
        {
            if (_coordinator == null)
            {
                return;
            }

            int count = _coordinator.Player.Inventory.Pool.Count;
            if (_useDigits)
            {
                _text.text = _labelText;
                float width = RuneUiKit.SetDigits(_countDigits, _countDigitSet, count.ToString(), 0f, false);
                _countDigits.anchoredPosition = new Vector2(-width * 0.5f, 0f);
                float height = (RuneUiKit.GetCharsetHeightCss(_countDigitSet) - _glyphPaddingCss * 2f) * RuneUiKit.Scale;
                _countBadge.sizeDelta = new Vector2(width, height) + _badgePadding;
                if (_badge != null)
                {
                    _badge.sizeDelta = new Vector2(_text.preferredWidth, _text.preferredHeight) + _badgePadding;
                }

                return;
            }

            _text.text = string.Format(_format, count);
            if (_badge != null)
            {
                _badge.sizeDelta = new Vector2(_text.preferredWidth, _text.preferredHeight) + _badgePadding;
            }
        }
    }
}
