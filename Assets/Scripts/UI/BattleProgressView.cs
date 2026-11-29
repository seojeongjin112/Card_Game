using System;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 라운드 번호와 현재 단계를 보여 준다. 상태를 들고 있지 않고 BattleController가 알려 줄 때만 바꾼다.
    public class BattleProgressView : MonoBehaviour
    {
        [SerializeField] private Text _roundText;
        [SerializeField] private Text _stepTitleText;
        [SerializeField] private Image[] _stepRows;
        [SerializeField] private Color _activeColor = new Color(0.95f, 0.35f, 0.25f, 1f);
        [SerializeField] private Color _idleColor = new Color(0f, 0f, 0f, 0f);
        [SerializeField] private string _roundFormat = "ROUND {0}";
        [SerializeField] private string _stepTitleFormat = "{0:00} {1}";
        [SerializeField] private string[] _stepNames = { "드래프트", "전투 패 구성", "쇼다운 준비", "피해 정산" };
        [SerializeField] private Text _headingText;
        [SerializeField] private Text _descriptionText;
        [SerializeField] private string[] _headings =
        {
            "이번 라운드에 더할 효과 카드를 고르세요.",
            "공격할 5장을 고르세요.",
            "쇼다운을 준비하세요.",
            "피해 정산 결과"
        };

        // 정산 단계의 설명은 비워 둔다. 같은 자리에 결과 문구(BattleResultView)가 나오기 때문이다.
        [SerializeField] private string[] _descriptions =
        {
            "3장 중 1장만 획득합니다. 효과 카드가 가득 차면 버릴 카드를 함께 고릅니다.",
            "포커 카드 7장 중 5장을 골라 족보를 만드세요. 액티브 효과 카드도 지금 사용할 수 있습니다.",
            "액티브 효과 카드를 쓰고 피해 정산을 누르세요. 제출은 취소할 수 있습니다.",
            string.Empty
        };

        [Header("RuneUI 그림 (현재 단계 줄의 주황 알약)")]
        [SerializeField] private string _stepSkinPath = "컴포넌트/단계표시";
        [SerializeField] private string _stepSkinLayer = "on_배경";
        [SerializeField] private float _stepShadowCss = 4f;
        [SerializeField] private Color _stepShadowColor = new Color(0.64f, 0.23f, 0.15f, 1f);

        [Header("라운드 숫자 그림 (RuneUI 숫자·문자세트)")]
        [SerializeField] private string _roundLabel = "ROUND";
        [SerializeField] private string _roundDigitSet = "라운드숫자";
        [SerializeField] private float _roundDigitGapCss = 8f;

        [Header("라운드 왼쪽 메뉴 버튼 (프로토타입 b-menu: 48x42, 라운드 글자와 12px 간격, 1440 기준)")]
        [SerializeField] private string _menuSkinPath = "컴포넌트/라운드표시";
        [SerializeField] private float _menuWidthCss = 48f;
        [SerializeField] private float _menuHeightCss = 42f;
        [SerializeField] private float _menuGapCss = 12f;
        [SerializeField] private float _menuShadowCss = 4f;
        [SerializeField] private Color _menuColor = new Color(0.247f, 0.298f, 0.278f, 1f);
        [SerializeField] private Color _menuShadowColor = new Color(0.133f, 0.165f, 0.153f, 1f);

        // "로비로 나가기"는 홈 탭으로 어둡게 바뀌며 넘어간다.
        [SerializeField] private string _lobbyTabId = "home";
        [SerializeField] private float _leaveFadeSeconds = 0.35f;

        private RectTransform _roundDigits;

        private void Awake()
        {
            SkinSteps();
            BuildMenuButton();
        }

        // 라운드 글자 자리 왼쪽 끝에 메뉴 버튼(☰)을 두고, 라운드 글자는 그만큼 오른쪽으로 민다. 누르면 설정 창이 뜬다.
        private void BuildMenuButton()
        {
            if (_roundText == null)
            {
                return;
            }

            float s = RuneUiKit.Scale;
            float width = _menuWidthCss * s;
            float height = _menuHeightCss * s;
            float shift = width + _menuGapCss * s;
            var textRect = _roundText.rectTransform;
            float left = textRect.anchoredPosition.x - textRect.sizeDelta.x * textRect.pivot.x;

            var image = UiBuild.AddImage("MenuButton", (RectTransform)textRect.parent, _menuColor);
            var rect = image.rectTransform;
            rect.anchorMin = textRect.anchorMin;
            rect.anchorMax = textRect.anchorMax;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(left, textRect.anchoredPosition.y + textRect.sizeDelta.y * (0.5f - textRect.pivot.y));

            var sprite = RuneUiKit.LoadBoxSprite(_menuSkinPath, "b-menu_배경");
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                image.color = Color.white;
            }

            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0f, -_menuShadowCss * s);
            shadow.effectColor = _menuShadowColor;
            AddMenuGlyph(rect);

            var button = image.gameObject.AddComponent<Button>();
            UiBuild.SetButtonColors(button, Color.white);
            var canvas = _roundText.canvas != null ? _roundText.canvas.rootCanvas : null;
            var font = _roundText.font;

            // 항복은 전투 진행을 맡은 컨트롤러가 처리한다. 씬에 하나뿐이라 시작할 때 한 번 찾아 둔다.
            var controller = FindAnyObjectByType<BattleController>();
            button.onClick.AddListener(() =>
            {
                if (canvas == null)
                {
                    return;
                }

                var root = (RectTransform)canvas.transform;
                bool canSurrender = controller != null && controller.CanSurrender;
                UiSettingsWindow.OpenBattleMenu(root, font, canSurrender,
                    () => controller?.Surrender(),
                    () => UiScreenFade.Create(root, _leaveFadeSeconds).GoTo(UiLobbyChrome.GetSceneName(_lobbyTabId)));
            });

            // 왼쪽 끝만 버튼만큼 오른쪽으로 옮기고 오른쪽 끝은 그대로 둔다.
            textRect.anchoredPosition += new Vector2(shift * (1f - textRect.pivot.x), 0f);
            textRect.sizeDelta -= new Vector2(shift, 0f);
        }

        // 에셋의 ☰ 글자 그림을 버튼 안 같은 자리에 놓는다(기본 글꼴에는 ☰가 없다).
        private void AddMenuGlyph(RectTransform button)
        {
            var layers = RuneUiKit.GetLayerRects(_menuSkinPath, "b-menu_글자");
            var sprite = layers.Count > 0 ? RuneUiKit.LoadLayerFile(_menuSkinPath, layers[0].File) : null;
            if (sprite == null)
            {
                return;
            }

            float s = RuneUiKit.Scale;
            var image = layers[0].Image;
            var box = layers[0].Box;
            var glyph = UiBuild.AddImage("Glyph", button, Color.white);
            glyph.sprite = sprite;
            glyph.raycastTarget = false;
            var rect = glyph.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(image.x - box.x, -(image.y - box.y)) * s;
            rect.sizeDelta = image.size * s;
        }

        // 라운드 숫자만 에셋 글자 그림으로 그린다. "ROUND" 글자는 그대로 두고 그 오른쪽에 숫자를 붙인다.
        // 글자 정렬이 왼쪽일 때만 자리를 계산할 수 있으므로, 다른 정렬이거나 세트가 없으면 예전처럼 글자로 쓴다.
        private bool ShowRoundDigits(int round)
        {
            if (_roundText.alignment != TextAnchor.MiddleLeft || !RuneUiKit.HasCharset(_roundDigitSet))
            {
                return false;
            }

            if (_roundDigits == null)
            {
                var go = new GameObject("RoundDigits", typeof(RectTransform));
                go.layer = _roundText.gameObject.layer;
                go.transform.SetParent(_roundText.transform, false);
                _roundDigits = (RectTransform)go.transform;
                _roundDigits.anchorMin = _roundDigits.anchorMax = _roundDigits.pivot = new Vector2(0f, 0.5f);
                _roundDigits.sizeDelta = Vector2.zero;
            }

            _roundText.text = _roundLabel;
            _roundDigits.anchoredPosition = new Vector2(_roundText.preferredWidth + _roundDigitGapCss * RuneUiKit.Scale, 0f);
            RuneUiKit.SetDigits(_roundDigits, _roundDigitSet, round.ToString(), 0f, false);
            return true;
        }

        private void SkinSteps()
        {
            var sprite = RuneUiKit.LoadBoxSprite(_stepSkinPath, _stepSkinLayer);
            if (sprite == null)
            {
                return;
            }

            // 그림에 이미 주황색이 들어 있어서 강조 색은 흰색(원래 그림 그대로)으로 바꾼다. 평소 줄은 투명이라 그대로 둔다.
            _activeColor = Color.white;
            float shadow = _stepShadowCss * RuneUiKit.Scale;
            foreach (var row in _stepRows)
            {
                row.sprite = sprite;
                row.type = Image.Type.Sliced;
                var effect = row.gameObject.AddComponent<Shadow>();
                effect.effectDistance = new Vector2(0f, -shadow);
                effect.effectColor = _stepShadowColor;
            }
        }

        // 단계가 바뀌었음을 알린다. 가운데 상자처럼 단계마다 구성이 달라지는 쪽이 자기 내용을 다시 그리는 데 쓴다.
        public event Action<int, BattlePhase> PhaseShown;

        public void Show(int round, BattlePhase phase)
        {
            if (!ShowRoundDigits(round))
            {
                _roundText.text = string.Format(_roundFormat, round);
            }

            int active = (int)phase;
            for (int i = 0; i < _stepRows.Length; i++)
            {
                _stepRows[i].color = i == active ? _activeColor : _idleColor;
            }

            if (_stepTitleText != null)
            {
                _stepTitleText.text = string.Format(_stepTitleFormat, active + 1, _stepNames[active]);
            }

            if (_headingText != null)
            {
                _headingText.text = _headings[active];
            }

            if (_descriptionText != null)
            {
                _descriptionText.text = _descriptions[active];
            }

            PhaseShown?.Invoke(round, phase);
        }
    }
}
