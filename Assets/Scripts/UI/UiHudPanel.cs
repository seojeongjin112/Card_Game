using System.Collections.Generic;
using Effect_Card;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 플레이어·상대의 HP 패널(나무 틀, 포커 칩, 20칸 HP 막대, 상태 칩). 부품 그림은 Resources/RuneUI/HUD부품에 있고,
    // 배치 안내서의 좌표(2배 픽셀, 원점은 패널 틀 바깥 사각형의 왼쪽 위)를 그대로 써서 씬의 기존 HUD 자리에 코드로 만든다.
    public class UiHudPanel : MonoBehaviour
    {
        private const string Folder = "RuneUI/HUD부품/";
        private const int CellCount = 20;

        // 2배 픽셀을 1920x1080 무대 단위로 바꾼다(RuneUI 그림의 Pixels Per Unit 150과 같은 비율).
        private const float Unit = 1f / 1.5f;

        private static readonly Vector2 FramePngSize = new Vector2(552f, 416f);
        private static readonly Vector2 PanelSize = new Vector2(524f, 384f);
        private static readonly Vector2 FrameMargin = new Vector2(8f, 8f);

        [SerializeField] private Color _goldColor = new Color(0.851f, 0.643f, 0.255f, 1f);
        [SerializeField] private Color _creamColor = new Color(1f, 0.945f, 0.816f, 1f);
        [SerializeField] private Color _mutedColor = new Color(0.624f, 0.796f, 0.722f, 1f);
        [SerializeField] private Color _dangerColor = new Color(1f, 0.416f, 0.333f, 1f);
        [SerializeField] private Color _badStatusColor = new Color(1f, 0.776f, 0.725f, 1f);
        [SerializeField] private Color _outlineColor = new Color(0.03f, 0.03f, 0.03f, 1f);
        [SerializeField] private float _dangerRatio = 0.3f;
        [SerializeField] private string[] _numberFonts = { "Times New Roman", "Georgia" };
        [SerializeField] private string _normalStatusText = "상태 이상 없음";
        [SerializeField] private string _shieldFormat = "실드 {0}";
        [SerializeField] private string _immuneText = "무적";
        [SerializeField] private string _dotFormat = "지속 피해 {0} · {1}턴";
        [SerializeField] private string _sealFormat = "패시브 봉인 {0}턴";
        [SerializeField] private string _confuseText = "패 혼란";

        private readonly Image[] _cells = new Image[CellCount];
        private Sprite _filledCell;
        private Sprite _emptyCell;
        private Sprite _normalStatus;
        private Sprite _badStatus;
        private Image _statusChip;
        private Text _statusLabel;
        private Text _nameText;
        private Text _subText;
        private Text _number;
        private Text _maxText;
        private RectTransform _numberRect;
        private Color _numberColor;
        private Color _tint = Color.white;
        private float _maxLabelX;

        public static bool IsAvailable => Resources.Load<Sprite>(Folder + "패널_틀") != null;

        // hud는 씬의 기존 HUD, bar는 그 안의 HP 막대다. 기존 글자와 막대는 숨기고, 막대는 새 HP 칸 위치로 옮겨
        // 피해 조각 같은 연출이 새 막대에서 나오게 한다.
        public static UiHudPanel Create(RectTransform hud, RectTransform bar, bool isPlayer, string title, string name, string subtitle, Font font)
        {
            var panel = hud.gameObject.AddComponent<UiHudPanel>();
            panel.Build(hud, bar, isPlayer, title, name, subtitle, font);
            return panel;
        }

        private void Build(RectTransform hud, RectTransform bar, bool isPlayer, string title, string name, string subtitle, Font font)
        {
            foreach (var text in hud.GetComponentsInChildren<Text>(true))
            {
                text.enabled = false;
            }

            // 틀 그림은 오른쪽 아래 그림자까지 포함하므로, 틀의 바깥 사각형이 원래 HUD 가운데에 오도록 중심을 옮긴다.
            hud.sizeDelta = FramePngSize * Unit;
            Vector2 centerShift = FramePngSize * 0.5f - (FrameMargin + PanelSize * 0.5f);
            hud.anchoredPosition += new Vector2(centerShift.x, -centerShift.y) * Unit;

            var frame = hud.GetComponent<Image>();
            frame.sprite = Load("패널_틀");
            frame.type = Image.Type.Simple;
            frame.color = Color.white;

            AddPiece("Chip", hud, Load(isPlayer ? "칩_나" : "칩_상대"), new Vector2(136f - 112f, 140f - 112f), new Vector2(224f, 224f));
            AddPiece("Suit", hud, Load(isPlayer ? "문양_스페이드" : "문양_다이아"), new Vector2(136f - 68f, 140f - 68f), new Vector2(136f, 136f));
            AddPiece("BarBack", hud, Load("막대_바탕"), new Vector2(32f, 252f), new Vector2(460f, 48f));

            _filledCell = Load(isPlayer ? "막대칸_초록" : "막대칸_빨강");
            _emptyCell = Load("막대칸_빈칸");
            for (int i = 0; i < CellCount; i++)
            {
                _cells[i] = AddPiece("Cell" + i, hud, _filledCell, new Vector2(44f + 21.8f * i, 262f), new Vector2(22f, 28f));
            }

            _normalStatus = Load("상태_정상");
            _badStatus = Load("상태_이상");
            _statusChip = AddPiece("StatusChip", hud, _normalStatus, new Vector2(32f, 304f), new Vector2(460f, 52f));
            _statusLabel = AddText("StatusText", hud, font, new Vector2(40f, 308f), new Vector2(444f, 44f), 23, _mutedColor, TextAnchor.MiddleCenter);

            var titleText = AddText("Title", hud, font, new Vector2(256f, 52f), new Vector2(250f, 32f), 22, _goldColor, TextAnchor.MiddleLeft);
            titleText.text = title;
            _nameText = AddText("PanelName", hud, font, new Vector2(256f, 92f), new Vector2(260f, 42f), 30, _creamColor, TextAnchor.MiddleLeft);
            _nameText.text = name;
            _subText = AddText("Subtitle", hud, font, new Vector2(256f, 138f), new Vector2(260f, 32f), 22, _mutedColor, TextAnchor.MiddleLeft);
            _subText.text = subtitle;

            var hpText = AddText("HpWord", hud, font, new Vector2(256f, 204f), new Vector2(44f, 40f), 24, _mutedColor, TextAnchor.LowerLeft);
            hpText.text = "HP";

            // 큰 숫자는 예시처럼 명조 계열로 쓰고, 어두운 테두리를 두른다.
            var numberFont = Font.CreateDynamicFontFromOSFont(_numberFonts, 64);
            _number = AddText("HpNumber", hud, numberFont != null ? numberFont : font, new Vector2(300f, 181f), new Vector2(150f, 74f), 64, _creamColor, TextAnchor.MiddleLeft);
            var outline = _number.gameObject.AddComponent<Outline>();
            outline.effectColor = _outlineColor;
            outline.effectDistance = new Vector2(4f, 4f);
            _numberRect = _number.rectTransform;

            // 운영체제 글꼴은 글자를 처음 그리기 전에는 폭이 틀리게 나와서, 숫자 모양을 미리 만들어 둔다.
            _number.font.RequestCharactersInTexture("0123456789", _number.fontSize, FontStyle.Bold);
            _numberColor = _creamColor;
            _maxText = AddText("HpMaxText", hud, font, new Vector2(444f, 204f), new Vector2(90f, 40f), 24, _mutedColor, TextAnchor.LowerLeft);

            // 피해 조각 연출과 글꼴 참조는 기존 막대를 계속 쓰므로, 지우지 않고 새 칸 위에 투명하게 겹쳐 둔다.
            if (bar != null)
            {
                MoveBar(hud, bar);
            }
        }

        private static void MoveBar(RectTransform hud, RectTransform bar)
        {
            foreach (var graphic in bar.GetComponentsInChildren<Graphic>(true))
            {
                graphic.enabled = false;
            }

            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0f, 1f);
            bar.anchoredPosition = new Vector2(36f + FrameMargin.x, -(256f + FrameMargin.y)) * Unit;
            bar.sizeDelta = new Vector2(452f, 40f) * Unit;
        }

        public void SetSubtitle(string subtitle)
        {
            _subText.text = subtitle;
        }

        public void SetName(string displayName)
        {
            _nameText.text = displayName;
        }

        // 남은 칸은 올림이라 HP가 1이라도 있으면 한 칸은 켜져 있다.
        public void SetHp(int current, int max)
        {
            int shown = Mathf.Max(0, current);
            int filled = max > 0 ? Mathf.CeilToInt(shown * CellCount / (float)max) : 0;
            for (int i = 0; i < CellCount; i++)
            {
                _cells[i].sprite = i < filled ? _filledCell : _emptyCell;
            }

            _numberColor = max > 0 && shown <= max * _dangerRatio ? _dangerColor : _creamColor;
            _number.text = shown.ToString();
            _number.color = _numberColor * _tint;
            _maxText.text = "/ " + max;

            // 숫자 폭이 바뀌면 "/ 최대값"이 바로 뒤에 붙도록 옮긴다.
            _maxLabelX = 300f + _number.preferredWidth + 10f;
            PlaceMax(1f);
        }

        // 피격 반응: HP 숫자가 커졌다 돌아오며 붉게 번쩍인다.
        public void SetHitFlash(float scale, Color tint)
        {
            _tint = tint;
            // 글자는 원래 Unit배로 줄여 둔 상태라 그 위에 피격 배율을 곱한다.
            _numberRect.localScale = new Vector3(Unit * scale, Unit * scale, 1f);
            _number.color = _numberColor * _tint;
            PlaceMax(scale);
        }

        // 해로운 상태가 하나라도 있으면 붉은 칩, 실드·무적처럼 이로운 것만 있거나 없으면 초록 칩이다.
        public void SetStatus(CombatantState state)
        {
            var parts = new List<string>();
            bool harmful = false;

            int dotDamage = 0;
            int dotTurns = 0;
            foreach (var dot in state.Dots)
            {
                dotDamage += dot.Damage;
                dotTurns = Mathf.Max(dotTurns, dot.Turns);
            }

            if (dotDamage > 0)
            {
                parts.Add(string.Format(_dotFormat, dotDamage, dotTurns));
                harmful = true;
            }

            if (state.StormRounds > 0)
            {
                parts.Add(string.Format(_sealFormat, state.StormRounds));
                harmful = true;
            }

            if (state.HasPendingConfuse)
            {
                parts.Add(_confuseText);
                harmful = true;
            }

            if (state.Shield > 0)
            {
                parts.Add(string.Format(_shieldFormat, "+" + state.Shield));
            }

            if (state.IsImmune)
            {
                parts.Add(_immuneText);
            }

            _statusChip.sprite = harmful ? _badStatus : _normalStatus;
            _statusLabel.text = parts.Count > 0 ? string.Join(" · ", parts) : _normalStatusText;
            _statusLabel.color = harmful ? _badStatusColor : _mutedColor;
        }

        private void PlaceMax(float numberScale)
        {
            float extra = _number.preferredWidth * (numberScale - 1f);
            var position = _maxText.rectTransform.anchoredPosition;
            position.x = (_maxLabelX + extra + FrameMargin.x) * Unit;
            _maxText.rectTransform.anchoredPosition = position;
        }

        private static Sprite Load(string name)
        {
            return Resources.Load<Sprite>(Folder + name);
        }

        // position은 틀 바깥 사각형 왼쪽 위 기준의 2배 픽셀 좌표다.
        private static Image AddPiece(string name, RectTransform parent, Sprite sprite, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(position.x + FrameMargin.x, -(position.y + FrameMargin.y)) * Unit;
            rect.sizeDelta = size * Unit;
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        // 글자는 2배 픽셀 크기로 만들고 통째로 줄여서, 작은 글자도 또렷하게 그려지게 한다.
        private static Text AddText(string name, RectTransform parent, Font font, Vector2 position, Vector2 size, int fontSize,
            Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(position.x + FrameMargin.x, -(position.y + FrameMargin.y)) * Unit;
            rect.sizeDelta = size;
            rect.localScale = new Vector3(Unit, Unit, 1f);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
