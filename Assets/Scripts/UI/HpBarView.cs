using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    public class HpBarView : MonoBehaviour
    {
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Text _label;
        [SerializeField] private string _format = "HP {0} / {1}";

        [Header("막대 위 HP 숫자 (프로토타입 HUD: 작은 HP + 큰 숫자 그림 + 작은 최대값)")]
        [SerializeField] private string _digitSet = "HP숫자_플레이어";
        [SerializeField] private string _hpLabelText = "HP";
        [SerializeField] private float _digitFontSize = 36f;
        [SerializeField] private float _assetDigitFontCss = 46f;
        [SerializeField] private int _hpLabelFontSize = 17;
        [SerializeField] private int _maxFontSize = 22;
        [SerializeField] private Color _mutedColor = new Color(0.624f, 0.796f, 0.722f, 1f);
        [SerializeField] private float _aboveBarGap = 5f;
        [SerializeField] private float _partGap = 8f;

        private RectTransform _digits;
        private Text _hpLabel;
        private Text _maxLabel;

        // 채움 막대는 스프라이트 없이도 그려지도록 앵커의 오른쪽 끝을 비율대로 옮겨 길이를 줄인다.
        public void SetHp(int current, int max)
        {
            float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            _fill.anchorMax = new Vector2(ratio, _fill.anchorMax.y);
            _label.text = string.Format(_format, current, max);
            ShowReadout(current, max);
        }

        // 숫자 그림 세트가 있으면 막대 안 글자를 숨기고 막대 바로 위에 "HP [큰 숫자] 최대값"을 놓는다.
        private void ShowReadout(int current, int max)
        {
            if (!RuneUiKit.HasCharset(_digitSet))
            {
                return;
            }

            if (_digits == null)
            {
                BuildReadout();
            }

            _label.enabled = false;
            float labelWidth = _hpLabel.preferredWidth;
            _digits.anchoredPosition = new Vector2(labelWidth + _partGap, _aboveBarGap + _digitFontSize * 0.5f);
            float height = RuneUiKit.GetCharsetHeightCss(_digitSet) * _digitFontSize / _assetDigitFontCss;
            float width = RuneUiKit.SetDigits(_digits, _digitSet, Mathf.Max(0, current).ToString(), height, false);
            _maxLabel.text = max.ToString();
            _maxLabel.rectTransform.anchoredPosition = new Vector2(labelWidth + _partGap * 2f + width, _aboveBarGap);
        }

        private void BuildReadout()
        {
            var bar = (RectTransform)transform;
            _hpLabel = AddText("HpLabel", bar, _hpLabelFontSize);
            _hpLabel.text = _hpLabelText;
            _hpLabel.rectTransform.anchoredPosition = new Vector2(0f, _aboveBarGap);
            _maxLabel = AddText("HpMax", bar, _maxFontSize);

            var go = new GameObject("HpDigits", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(bar, false);
            _digits = (RectTransform)go.transform;
            _digits.anchorMin = _digits.anchorMax = new Vector2(0f, 1f);
            _digits.pivot = new Vector2(0f, 0.5f);
            _digits.sizeDelta = Vector2.zero;
        }

        // 막대 왼쪽 위 모서리를 기준으로, 글자 아래쪽이 막대 위에 닿게 붙인다.
        private Text AddText(string name, RectTransform parent, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(0f, fontSize * 1.2f);
            var text = go.AddComponent<Text>();
            text.font = _label.font;
            text.fontSize = fontSize;
            text.color = _mutedColor;
            text.alignment = TextAnchor.LowerLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
