using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 손패 위 도구 줄: 선택한 장수와, 5장을 골랐을 때의 현재 족보를 실시간으로 보여 준다.
    public class HandToolsView : MonoBehaviour
    {
        [SerializeField] private PokerHandView _handView;
        [SerializeField] private PokerHandScoreTable _scoreTable;
        [SerializeField] private Text _summaryText;
        [SerializeField] private Text _rankText;
        [SerializeField] private string _summaryFormat = "전투 패 {0}장 · 선택 {1} / {2}";
        [SerializeField] private string _rankFormat = "현재 족보  {0}";
        [SerializeField] private string _rankEmptyText = "—";
        [SerializeField] private string _rankValueFormat = "{0} · {1}점";

        [Header("리롤 칩 (프로토타입 도구줄 tRr, RuneUI 도구줄 그림)")]
        [SerializeField] private string _rerollIdleFormat = "리롤 {0} · 대기";
        [SerializeField] private string _rerollActiveFormat = "리롤 {0} · 선택 중";
        [SerializeField] private string _chipIdlePath = "컴포넌트/도구줄/기본";
        [SerializeField] private string _chipActivePath = "컴포넌트/도구줄/리롤모드";
        [SerializeField] private string _chipLayer = "tRr_tchip_배경";
        [SerializeField] private Color _chipIdleColor = new Color(0.071f, 0.247f, 0.2f, 1f);
        [SerializeField] private Color _chipActiveColor = new Color(0.902f, 0.639f, 0.235f, 1f);
        [SerializeField] private Color _chipIdleTextColor = new Color(0.875f, 0.953f, 0.918f, 1f);
        [SerializeField] private Color _chipActiveTextColor = new Color(0.067f, 0.067f, 0.067f, 1f);

        // 1440 기준: 족보 글자 끝에서 18px 떨어지고, 높이 21px, 글자 12px. 무대 배율을 곱해 쓴다.
        [SerializeField] private float _chipGapCss = 18f;
        [SerializeField] private float _chipHeightCss = 21f;
        [SerializeField] private float _chipFontCss = 12f;
        [SerializeField] private float _chipPaddingCss = 16f;

        private PokerHandEvaluator _evaluator;
        private Image _chip;
        private Text _chipText;
        private Sprite _chipIdleSprite;
        private Sprite _chipActiveSprite;

        private void Awake()
        {
            _evaluator = new PokerHandEvaluator(_scoreTable);
            BuildChip();
        }

        private void BuildChip()
        {
            _chipIdleSprite = RuneUiKit.LoadBoxSprite(_chipIdlePath, _chipLayer);
            _chipActiveSprite = RuneUiKit.LoadBoxSprite(_chipActivePath, _chipLayer);

            var go = new GameObject("RerollChip", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(_rankText.transform.parent, false);
            _chip = go.AddComponent<Image>();
            _chip.raycastTarget = false;
            var rect = _chip.rectTransform;
            rect.anchorMin = rect.anchorMax = _rankText.rectTransform.anchorMin;
            rect.pivot = new Vector2(0f, 0.5f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.layer = gameObject.layer;
            textGo.transform.SetParent(rect, false);
            _chipText = textGo.AddComponent<Text>();
            _chipText.font = _rankText.font;
            _chipText.fontSize = Mathf.RoundToInt(_chipFontCss * RuneUiKit.Scale);
            _chipText.fontStyle = FontStyle.Bold;
            _chipText.alignment = TextAnchor.MiddleCenter;
            _chipText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _chipText.raycastTarget = false;
            var textRect = _chipText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        }

        // 리롤 칩은 족보 글자 바로 뒤에 붙는다. 족보 글자 길이가 바뀔 때마다 자리를 다시 잡는다.
        private void RefreshChip()
        {
            bool active = _handView.IsRerollMode;
            var sprite = active ? _chipActiveSprite : _chipIdleSprite;
            _chip.sprite = sprite;
            _chip.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            _chip.color = sprite != null ? Color.white : active ? _chipActiveColor : _chipIdleColor;
            _chipText.color = active ? _chipActiveTextColor : _chipIdleTextColor;
            _chipText.text = string.Format(active ? _rerollActiveFormat : _rerollIdleFormat, _handView.RerollsRemaining);

            var rank = _rankText.rectTransform;
            float left = rank.anchoredPosition.x - rank.sizeDelta.x * rank.pivot.x;
            var rect = _chip.rectTransform;
            rect.anchoredPosition = new Vector2(left + _rankText.preferredWidth + _chipGapCss * RuneUiKit.Scale, rank.anchoredPosition.y);
            rect.sizeDelta = new Vector2(_chipText.preferredWidth + _chipPaddingCss * RuneUiKit.Scale, _chipHeightCss * RuneUiKit.Scale);
        }

        private void OnEnable()
        {
            _handView.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            _handView.Changed -= Refresh;
        }

        private void Refresh()
        {
            _summaryText.text = string.Format(_summaryFormat, _handView.HandCount, _handView.SelectedCount, _handView.MaxSelectCount);

            // 족보 판정은 정확히 5장이 있어야 하므로, 다 고르기 전에는 빈 값으로 둔다.
            string rank = _rankEmptyText;
            if (_handView.SelectedCount == _handView.MaxSelectCount)
            {
                var result = _evaluator.Evaluate(_handView.GetSelectedCards());
                rank = string.Format(_rankValueFormat, result.Name, result.Score);
            }

            _rankText.text = string.Format(_rankFormat, rank);
            RefreshChip();
        }
    }
}
