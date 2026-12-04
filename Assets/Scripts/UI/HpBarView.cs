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
        private Image[] _digitImages = new Image[0];
        private Color _digitTint = Color.white;
        private float _digitsWidth;
        private float _maxLabelX;

        // 피격 반응이 HP 숫자를 키우고 붉게 물들일 대상이 숫자 그림인지 알려 준다. 시작 전에 정해져야 해서 Awake에서 만든다.
        public bool HasReadout => _panel != null || _digits != null;

        private UiHudPanel _panel;
        private int _lastCurrent;
        private int _lastMax;
        private bool _held;

        // 새 HP 패널이 있으면 이 막대는 값만 받아 패널에 넘긴다. 이미 받은 값이 있으면 바로 보여 준다.
        public void AttachPanel(UiHudPanel panel)
        {
            _panel = panel;
            if (_lastMax > 0)
            {
                _panel.SetHp(_lastCurrent, _lastMax);
            }
        }

        private void Awake()
        {
            if (RuneUiKit.HasCharset(_digitSet))
            {
                BuildReadout();
            }
        }

        // 프로토타입 hpHit: HP 숫자가 커졌다 돌아오며 붉게 번쩍인다. 숫자 그림이 바뀌어도 같은 색이 이어지게 색을 기억해 둔다.
        public void SetHitFlash(float scale, Color tint)
        {
            if (_panel != null)
            {
                _panel.SetHitFlash(scale, tint);
                return;
            }

            if (_digits == null)
            {
                return;
            }

            _digits.localScale = new Vector3(scale, scale, 1f);
            _digitTint = tint;
            ApplyDigitTint();

            // 숫자는 왼쪽 끝을 기준으로 커지므로, 커진 만큼 최대값 글자를 오른쪽으로 비켜 겹치지 않게 한다.
            _maxLabel.rectTransform.anchoredPosition = new Vector2(_maxLabelX + _digitsWidth * (scale - 1f), _aboveBarGap);
        }

        private void ApplyDigitTint()
        {
            foreach (var image in _digitImages)
            {
                if (image != null)
                {
                    image.color = _digitTint;
                }
            }
        }

        // 채움 막대는 스프라이트 없이도 그려지도록 앵커의 오른쪽 끝을 비율대로 옮겨 길이를 줄인다.
        public void SetHp(int current, int max)
        {
            _lastCurrent = current;
            _lastMax = max;
            if (_held)
            {
                return;
            }

            Render(current, max);
        }

        // 정산 연출이 타격 순간에 이르기 전에 HP가 먼저 줄어 보이지 않게, 그동안은 화면 값을 붙들어 둔다.
        public void Hold()
        {
            _held = true;
        }

        public void Release()
        {
            if (!_held)
            {
                return;
            }

            _held = false;
            Render(_lastCurrent, _lastMax);
        }

        private void Render(int current, int max)
        {
            if (_panel != null)
            {
                _panel.SetHp(current, max);
                return;
            }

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

            // 숫자를 다시 그릴 때만 그림 목록을 새로 잡는다. 지운 숫자는 꺼져 있어서 목록에 들어오지 않는다.
            _digitImages = _digits.GetComponentsInChildren<Image>();
            ApplyDigitTint();
            _maxLabel.text = max.ToString();
            _digitsWidth = width;
            _maxLabelX = labelWidth + _partGap * 2f + width;
            float grow = _digits.localScale.x - 1f;
            _maxLabel.rectTransform.anchoredPosition = new Vector2(_maxLabelX + _digitsWidth * grow, _aboveBarGap);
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
