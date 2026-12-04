using System.Collections.Generic;
using Core;
using Effect_Card;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poker_Card
{
    // 시작 화면(프로토타입의 홈 화면). 큰 대표 카드와 DUEL 패널, 난이도를 고르는 연습 듀얼 줄, 게임 방법 창이 있다.
    // 씬에는 이 컴포넌트가 붙은 빈 오브젝트 하나와 카메라만 두고, 화면은 모두 코드가 만든다.
    // 게임 시작을 누르면 고른 난이도를 GameSession에 담아 전투 씬으로 넘어간다.
    public class TitleScreen : MonoBehaviour
    {
        private const int MiniCardCount = 5;
        private const float MiniCardWidth = 100f;
        private const float MiniCardGap = 12f;
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float BigButtonDepth = 8f;
        private const float BigButtonWidth = 300f;

        [Header("데이터와 씬")]
        [SerializeField] private EffectCardDatabase _effectDatabase;
        [SerializeField] private PokerCardDatabase _pokerDatabase;
        [SerializeField] private string _gameSceneName = "Card";
        [SerializeField] private string _practiceSceneName = "Practice";
        [SerializeField] private string _resumeTitle = "진행 중인 연습 듀얼이 있습니다";
        [SerializeField] private string _resumeMessageFormat = "{0} 난이도 · {1}라운드부터 이어서 할 수 있습니다. 새로 하면 진행 중인 대전은 사라집니다.";
        [SerializeField] private string _resumeLabel = "이어하기";
        [SerializeField] private string _newGameLabel = "새 게임";

        [Header("문구")]
        [SerializeField] private string _logoWord = "RUNE DUEL";
        [SerializeField] private string _logoSub = "룬 결투";
        [SerializeField] private string _duelWord = "DUEL";
        [SerializeField] private string _heroLabel = "MY ACE";
        [SerializeField] private string _heroHeading = "이번 판을 끝내는 한 장";
        [SerializeField] private string _heroDescription = "포커 족보와 효과 카드로 상대의 HP를 먼저 0으로 만드세요.";
        [SerializeField] private string _deckFormat = "효과 덱 · {0} 중심 · {1}장";
        [SerializeField] private string[] _suitNames = { "스페이드", "하트", "다이아", "클로버" };
        [SerializeField] private string _panelTitle = "1VS1 듀얼";
        [SerializeField] private string _panelNote = "HP를 먼저 0으로";
        [SerializeField] private string _startLabel = "게임 시작";
        [SerializeField] private string _startSub = "START";
        [SerializeField] private string _quitLabel = "종료";
        [SerializeField] private string _quitSub = "QUIT";
        [SerializeField] private string _soloSmall = "SOLO · VS AI";
        [SerializeField] private string _soloTitle = "연습 듀얼";
        [SerializeField] private string _howSmall = "HOW TO PLAY";
        [SerializeField] private string _howTitle = "게임 방법";
        [SerializeField] private string _howPill = "처음이라면";
        [SerializeField] private string _recordSmall = "최근 기록";
        [SerializeField] private string _recordTitle = "기록 없음";
        [SerializeField] private string[] _difficultyNames = { "쉬움", "보통", "어려움" };
        [SerializeField] private string _closeLabel = "닫기";
        [SerializeField, TextArea(6, 14)]
        private string _howToBody =
            "1. 라운드마다 효과 카드 3장 중 1장을 골라 장착합니다.\n" +
            "2. 포커 카드 7장 중 5장을 골라 족보를 만들고 제출합니다.\n" +
            "3. 액티브 효과 카드를 써서 점수를 올리거나 방어를 준비합니다.\n" +
            "4. 최종 점수 = (족보 점수 + 보너스) × 배율. 점수가 높은 쪽이 이깁니다.\n" +
            "5. 두 점수의 차이만큼 진 쪽의 HP가 줄고, HP가 0이 되면 전투가 끝납니다.\n" +
            "6. 리롤은 라운드마다 정해진 횟수만 쓸 수 있습니다.";

        [Header("색")]
        [SerializeField] private Color _backInner = new Color(0.07f, 0.27f, 0.2f, 1f);
        [SerializeField] private Color _backOuter = new Color(0.01f, 0.06f, 0.045f, 1f);
        [SerializeField] private Color _barColor = new Color(0.008f, 0.045f, 0.035f, 0.94f);
        [SerializeField] private Color _lineColor = new Color(0.18f, 0.34f, 0.29f, 1f);
        [SerializeField] private Color _panelColor = new Color(0.03f, 0.125f, 0.095f, 1f);
        [SerializeField] private Color _borderColor = new Color(0.9f, 0.95f, 0.92f, 1f);
        [SerializeField] private Color _rowColor = new Color(0.055f, 0.19f, 0.14f, 1f);
        [SerializeField] private Color _textColor = new Color(0.957f, 0.945f, 0.91f, 1f);
        [SerializeField] private Color _mutedColor = new Color(0.62f, 0.76f, 0.7f, 1f);
        [SerializeField] private Color _goldColor = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private Color _logoColor = new Color(0.56f, 0.63f, 0.6f, 1f);
        [SerializeField] private Color _duelColor = new Color(1f, 0.8f, 0.32f, 1f);
        [SerializeField] private Color _duelShadow = new Color(0.55f, 0.28f, 0.05f, 1f);
        [SerializeField] private Color _redButton = new Color(1f, 0.353f, 0.235f, 1f);
        [SerializeField] private Color _blueButton = new Color(0.165f, 0.42f, 0.741f, 1f);
        [SerializeField] private Color _grayButton = new Color(0.247f, 0.298f, 0.278f, 1f);
        [SerializeField] private Color _heroShadow = new Color(0.9f, 0.62f, 0.18f, 1f);

        [SerializeField] private string _backgroundPath = "RuneUI/배경/title_table";

        [Header("RuneUI 그림 (배경만 입히고 글자와 배치는 그대로, 1440 기준 px)")]
        [SerializeField] private string _duelSkinPath = "컴포넌트/홈_대전패널";
        [SerializeField] private string _rowSkinPath = "컴포넌트/홈_행버튼_연습듀얼/기본";
        [SerializeField] private string _howPillSkinPath = "컴포넌트/홈_행버튼_게임방법/기본";
        [SerializeField] private float _panelShadowCss = 8f;
        [SerializeField] private Color _panelShadowColor = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField] private float _bigButtonShadowCss = 6f;
        [SerializeField] private Color _redButtonShadow = new Color(0.55f, 0.194f, 0.129f, 1f);
        [SerializeField] private Color _blueButtonShadow = new Color(0.091f, 0.231f, 0.408f, 1f);
        [Header("대표 카드 ACE (프로토타입 .ace, 1440 기준 px를 무대 배율로)")]
        [SerializeField] private string _aceSkinPath = "컴포넌트/AI난이도_카드";
        [SerializeField] private string _aceSkinLayer = "pr-ai_배경";
        [SerializeField] private string _aceIconPath = "컴포넌트/홈_대표카드";
        [SerializeField] private string _aceIconCardName = "심판";
        [SerializeField] private Vector2 _aceSizeCss = new Vector2(308f, 438f);
        [SerializeField] private float _acePaddingCss = 20f;
        [SerializeField] private float _aceShadowCss = 10f;
        [SerializeField] private Color _aceShadowColor = new Color(0.902f, 0.639f, 0.235f, 1f);
        [SerializeField] private float _aceCodeFontCss = 40f;
        [SerializeField] private float _aceTagFontCss = 12f;
        [SerializeField] private float _aceIconCss = 130f;
        [SerializeField] private float _aceNameFontCss = 34f;
        [SerializeField] private float _aceDescFontCss = 13f;
        [SerializeField] private Color _aceInk = new Color(0.067f, 0.067f, 0.067f, 1f);
        [SerializeField] private Color _aceMuted = new Color(0.4f, 0.4f, 0.4f, 1f);
        [SerializeField] private Color _aceDescColor = new Color(0.267f, 0.267f, 0.267f, 1f);
        [SerializeField] private string[] _aceGradeNames = { "일반", "희귀", "영웅", "전설" };
        [SerializeField] private string _aceActiveName = "액티브";
        [SerializeField] private string _acePassiveName = "패시브";
        [Header("홈 카드 마우스 반응 (프로토타입 bindTilt3D 20°, .mc:hover 위로 6px · -2deg)")]
        [SerializeField] private float _homeCardTiltDegrees = 20f;
        [SerializeField] private float _miniHoverLiftCss = 6f;
        [SerializeField] private float _miniHoverRollDegrees = 2f;
        [SerializeField] private float _rowShadowCss = 5f;
        [SerializeField] private Color _rowShadowColor = new Color(0.024f, 0.125f, 0.102f, 1f);
        [SerializeField] private Color[] _difficultyColors =
        {
            new Color(0.24f, 0.78f, 0.55f, 1f),
            new Color(0.18f, 0.64f, 0.42f, 1f),
            new Color(1f, 0.353f, 0.235f, 1f)
        };

        [Header("움직임")]
        [SerializeField] private float _fadeSeconds = 0.5f;
        [SerializeField] private float _heroBobHeight = 10f;
        [SerializeField] private float _heroBobPeriod = 4.5f;
        [SerializeField] private float _introSeconds = 0.6f;
        [SerializeField] private float _introRise = 24f;

        private Font _font;
        private RectTransform _root;
        private UiScreenFade _fadeScreen;
        private CanvasGroup _content;
        private RectTransform _stage;
        private RectTransform _hero;
        private UiAceCard _aceCard;
        private readonly List<UiCardSpin> _fanSpins = new List<UiCardSpin>();
        private Image _aceShine;
        private Vector2 _heroRest;
        private Suit _topSuit = Suit.Spade;
        private Text _difficultyText;
        private Image _difficultyPill;
        private GameObject _howToWindow;
        private int _difficultyIndex = 1;
        private float _clock;

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (GameSession.HasDifficulty)
            {
                _difficultyIndex = (int)GameSession.Difficulty;
            }

            EnsureEventSystem();
            BuildCanvas();
            BuildBackground();
            BuildContent();
            BuildHowToWindow();
            BuildFade();
            RefreshDifficulty();
        }

        private void Update()
        {
            _clock += Time.unscaledDeltaTime;

            if (_hero != null)
            {
                float bob = Mathf.Sin(_clock / _heroBobPeriod * Mathf.PI * 2f) * _heroBobHeight;
                _hero.anchoredPosition = _heroRest + Vector2.up * bob;
            }

            if (_content != null)
            {
                float fit = Mathf.Min(_root.rect.width / ReferenceWidth, _root.rect.height / ReferenceHeight);
                _stage.localScale = Vector3.one * fit;

                float intro = Mathf.Clamp01(_clock / _introSeconds);
                _content.alpha = intro;
                _stage.localPosition = Vector3.down * (_introRise * fit * (1f - intro));
            }

        }

        private void StartGame()
        {
            if (_fadeScreen.IsLeaving)
            {
                return;
            }

            GameSession.Difficulty = (EnemyDifficulty)_difficultyIndex;
            GameSession.ResumeBattle = false;
            _fadeScreen.GoTo(_gameSceneName);
        }

        // 아래 탭에서 다른 화면을 고르면 그 씬으로 넘어간다.
        private void OnTabSelected(string id)
        {
            _fadeScreen.GoTo(UiLobbyChrome.GetSceneName(id));
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // 연습 듀얼 줄(과 그 난이도 알약)은 프로토타입처럼 AI 난이도를 고르는 연습 화면으로 넘어간다.
        // 나가 둔 대전이 저장돼 있으면 먼저 이어서 할지 새로 할지 묻는다.
        private void OpenPractice()
        {
            if (_fadeScreen.IsLeaving)
            {
                return;
            }

            if (!BattleSaveStore.TryLoad(out var save))
            {
                _fadeScreen.GoTo(_practiceSceneName);
                return;
            }

            int level = Mathf.Clamp((int)save.Difficulty, 0, _difficultyNames.Length - 1);
            string message = string.Format(_resumeMessageFormat, _difficultyNames[level], save.Round);
            UiConfirmWindow.Show(_root, _font, _resumeTitle, message, _resumeLabel, false, () => ResumeBattle(save),
                _newGameLabel, StartNewPractice);
        }

        private void ResumeBattle(BattleSaveData save)
        {
            GameSession.Difficulty = save.Difficulty;
            GameSession.ResumeBattle = true;
            _fadeScreen.GoTo(_gameSceneName);
        }

        private void StartNewPractice()
        {
            BattleSaveStore.Delete();
            _fadeScreen.GoTo(_practiceSceneName);
        }

        private void RefreshDifficulty()
        {
            _difficultyText.text = _difficultyNames[_difficultyIndex];
            _difficultyPill.color = _difficultyColors[_difficultyIndex];
        }

        // ---------- 만들기 ----------

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private void BuildCanvas()
        {
            _root = UiBuild.CreateCanvas(transform, "TitleCanvas");
        }

        private void BuildBackground()
        {
            var back = UiBuild.BuildBackdrop(_root, _font, _backInner, _backOuter);
            var picture = Resources.Load<Sprite>(_backgroundPath);
            if (picture == null)
            {
                return;
            }

            // 화면 비율이 달라도 그림이 찌그러지지 않고 화면을 꽉 채우도록 넘치는 쪽을 잘라 낸다.
            back.sprite = picture;
            var fitter = back.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = picture.rect.width / picture.rect.height;
        }

        private void BuildContent()
        {
            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(_root, false);
            var contentRect = (RectTransform)contentGo.transform;

            // 화면 비율이 달라도 프로토타입처럼 1920x1080 무대가 통째로 맞춰지도록, 고정 크기 무대를 만들어 배율만 조절한다.
            Center(contentRect, new Vector2(ReferenceWidth, ReferenceHeight), Vector2.zero);
            _stage = contentRect;
            _content = contentGo.AddComponent<CanvasGroup>();

            BuildTopBar(contentRect);
            BuildHero(contentRect);
            BuildFan(contentRect);
            BuildPanel(contentRect);
            BuildRows(contentRect);

            // 대표 카드를 누를 때의 링·파편은 다른 홈 요소보다 위에 그려지도록 맨 마지막에 연출 레이어를 만든다.
            var spawner = UiFxSpawner.Create(contentRect, _font);
            _aceCard = _hero.gameObject.AddComponent<UiAceCard>();
            _aceCard.Initialize(_aceShine, spawner);
            foreach (var spin in _fanSpins)
            {
                spin.Initialize(spawner, spin.transform.Find("Face"));
            }
        }

        private void BuildTopBar(RectTransform parent)
        {
            UiLobbyChrome.BuildTopBar(parent, _font, _logoWord, _logoSub, null, _quitLabel, QuitGame);
            UiLobbyChrome.BuildTabBar(parent, _font, "home", OnTabSelected);
        }

        // 왼쪽의 큰 대표 카드와 그 옆의 문구, 현재 덱 미리보기 카드 5장.
        private void BuildHero(RectTransform parent)
        {
            // 프로토타입 .ace-show(왼쪽 40, 위 44, 340x470) 안쪽 16px에 카드가 놓인다. 우리 무대에서는 같은 가운데 자리에 둔다.
            Vector2 size = _aceSizeCss * RuneUiKit.Scale;
            var heroGo = new GameObject("Hero", typeof(RectTransform));
            heroGo.transform.SetParent(parent, false);
            _hero = (RectTransform)heroGo.transform;
            Place(_hero, 64f, 168f, 444f, 600f);
            _hero.pivot = new Vector2(0.5f, 0.5f);
            _hero.anchoredPosition += new Vector2(222f, -300f);
            _hero.sizeDelta = size;
            _heroRest = _hero.anchoredPosition;

            var hit = heroGo.AddComponent<Image>();
            hit.color = Color.clear;
            BuildAce(_hero, size);

            var label = AddText("HeroLabel", parent, 20, _goldColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            label.text = _heroLabel;
            Place(label.rectTransform, 560f, 236f, 400f, 30f);

            var heading = AddText("HeroHeading", parent, 48, _textColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            heading.text = _heroHeading;
            Place(heading.rectTransform, 560f, 272f, 560f, 70f);

            var description = AddText("HeroDescription", parent, 20, _mutedColor, FontStyle.Normal, TextAnchor.UpperLeft);
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.text = _heroDescription;
            Place(description.rectTransform, 560f, 352f, 560f, 60f);

            var deck = AddText("HeroDeck", parent, 22, _textColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            var playerDeck = _effectDatabase != null ? PlayerDeckStore.LoadEditable(_effectDatabase) : new List<EffectCardData>();
            _topSuit = GetTopSuit(playerDeck);
            deck.text = string.Format(_deckFormat, _suitNames[(int)_topSuit], playerDeck.Count);
            Place(deck.rectTransform, 560f, 432f, 560f, 32f);

            BuildMiniCards(parent);
        }

        // 대표 카드: 흰 바탕·검은 5px 테두리 카드에 금색 그림자, 위에는 카드 코드와 "등급 · 종류", 가운데 큰 분류 아이콘, 아래에 이름과 설명.
        // MVP 기록이 아직 없으므로 프로토타입 기본값처럼 Q♠를 건다.
        private void BuildAce(RectTransform hero, Vector2 size)
        {
            var sprite = RuneUiKit.LoadBoxSprite(_aceSkinPath, _aceSkinLayer);
            float shadow = _aceShadowCss * RuneUiKit.Scale;
            var back = AddImage("AceShadow", hero, _aceShadowColor);
            Center(back.rectTransform, size, new Vector2(shadow, -shadow));
            back.raycastTarget = false;

            var card = AddImage("AceCard", hero, Color.white);
            Center(card.rectTransform, size, Vector2.zero);
            card.raycastTarget = false;
            if (sprite != null)
            {
                foreach (var image in new[] { back, card })
                {
                    image.sprite = sprite;
                    image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                }

                back.color = _aceShadowColor;
                card.color = Color.white;
            }

            // 빛 한 점이 카드 모양 밖으로 번지지 않게 카드 그림을 가림막으로 쓴다.
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            _aceShine = AddImage("AceShine", card.rectTransform, Color.clear);
            _aceShine.raycastTarget = false;

            var data = _effectDatabase != null ? _effectDatabase.Find(Suit.Spade, Rank.Queen) : null;
            if (data == null)
            {
                return;
            }

            float scale = RuneUiKit.Scale;
            float pad = _acePaddingCss * scale;
            var cardRect = card.rectTransform;

            int codeSize = Mathf.RoundToInt(_aceCodeFontCss * scale);
            var code = AddText("AceCode", cardRect, codeSize, _aceMuted, FontStyle.Bold, TextAnchor.MiddleLeft);
            code.text = EffectCardFace.GetCodeText(data);
            PlaceTopLeft(code.rectTransform, pad, pad, size.x * 0.5f, codeSize * 1.3f);

            var tag = AddText("AceTag", cardRect, Mathf.RoundToInt(_aceTagFontCss * scale), _aceMuted, FontStyle.Bold, TextAnchor.MiddleRight);
            tag.text = _aceGradeNames[(int)data.Grade] + " · " + (data.IsActive ? _aceActiveName : _acePassiveName);
            PlaceTopLeft(tag.rectTransform, size.x * 0.5f, pad, size.x * 0.5f - pad, codeSize * 1.3f);

            int nameSize = Mathf.RoundToInt(_aceNameFontCss * scale);
            int descSize = Mathf.RoundToInt(_aceDescFontCss * scale);
            var desc = AddText("AceDesc", cardRect, descSize, _aceDescColor, FontStyle.Normal, TextAnchor.LowerLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.text = data.Description;
            float descHeight = descSize * 2.6f;
            PlaceTopLeft(desc.rectTransform, pad, size.y - pad - descHeight, size.x - pad * 2f, descHeight);

            var name = AddText("AceName", cardRect, nameSize, _aceInk, FontStyle.Bold, TextAnchor.LowerLeft);
            name.text = data.DisplayName;
            float nameTop = size.y - pad - descHeight - nameSize * 1.3f;
            PlaceTopLeft(name.rectTransform, pad, nameTop, size.x - pad * 2f, nameSize * 1.3f);

            // 큰 분류 아이콘: 대표 카드용 큰 그림이 있는 카드는 그것을, 아니면 효과 카드 그림의 아이콘을 키워 쓴다.
            var iconSprite = data.DisplayName == _aceIconCardName ? RuneUiKit.LoadBoxSprite(_aceIconPath, "ico_그래픽") : null;
            if (iconSprite == null)
            {
                iconSprite = RuneUiKit.LoadBoxSprite(EffectCardFace.GetArtPath(data), "ico_그래픽");
            }

            if (iconSprite != null)
            {
                float iconSize = _aceIconCss * scale;
                float artTop = pad + codeSize * 1.3f;
                // 아이콘 그림에 이미 문양 색(검정·빨강)이 들어 있어서 색을 곱하지 않는다.
                var icon = AddImage("AceIcon", cardRect, Color.white);
                icon.sprite = iconSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                PlaceTopLeft(icon.rectTransform, (size.x - iconSize) * 0.5f, artTop + (nameTop - artTop - iconSize) * 0.5f, iconSize, iconSize);
            }
        }

        private static void PlaceTopLeft(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        // 스페이드 효과 카드 중 낮은 숫자부터 5장을 작은 카드로 늘어놓는다.
        private void BuildMiniCards(RectTransform parent)
        {
            if (_effectDatabase == null)
            {
                return;
            }

            var picks = new List<EffectCardData>();
            foreach (var card in PlayerDeckStore.LoadEditable(_effectDatabase))
            {
                if (card.Suit == _topSuit)
                {
                    picks.Add(card);
                }
            }

            // Ace를 1로 보고 낮은 숫자부터 세운다(프로토타입도 A·2·3·4·5 순서).
            picks.Sort((a, b) => GetLowRank(a.Rank).CompareTo(GetLowRank(b.Rank)));

            for (int i = 0; i < MiniCardCount && i < picks.Count; i++)
            {
                var card = picks[i];
                float left = 560f + i * (MiniCardWidth + MiniCardGap);
                var border = AddImage("MiniBorder", parent, new Color(0.08f, 0.1f, 0.1f, 1f));
                Place(border.rectTransform, left, 484f, MiniCardWidth, 144f);

                // 기울기는 카드 가운데를 축으로 해야 자연스러워서, 자리는 그대로 두고 기준점만 가운데로 옮긴다.
                var borderRect = border.rectTransform;
                borderRect.pivot = new Vector2(0.5f, 0.5f);
                borderRect.anchoredPosition += new Vector2(MiniCardWidth * 0.5f, -144f * 0.5f);
                border.gameObject.AddComponent<UiCardTilt>().Configure(_homeCardTiltDegrees,
                    _miniHoverLiftCss * RuneUiKit.Scale, _miniHoverRollDegrees);
                // 새 효과 카드 그림이 있으면 그것을 그대로 보여 준다. 없는 카드만 글자 카드로 남는다.
                var art = EffectCardFace.LoadFullArt(card);
                if (art != null)
                {
                    border.color = Color.clear;
                    var picture = AddImage("MiniArt", border.rectTransform, Color.white);
                    picture.sprite = art;
                    picture.preserveAspect = true;
                    picture.raycastTarget = false;
                    Stretch(picture.rectTransform);
                    continue;
                }

                var paper = AddImage("MiniPaper", border.rectTransform, new Color(0.97f, 0.96f, 0.92f, 1f));
                Stretch(paper.rectTransform);
                paper.rectTransform.offsetMin = new Vector2(4f, 4f);
                paper.rectTransform.offsetMax = new Vector2(-4f, -4f);

                var code = AddText("Code", paper.rectTransform, 24, new Color(0.1f, 0.1f, 0.1f, 1f), FontStyle.Bold, TextAnchor.UpperLeft);
                code.text = EffectCardFace.GetCodeText(card);
                Place(code.rectTransform, 8f, 6f, 84f, 32f);

                var name = AddText("Name", paper.rectTransform, 17, new Color(0.15f, 0.15f, 0.15f, 1f), FontStyle.Bold, TextAnchor.UpperLeft);
                name.text = card.DisplayName;
                Place(name.rectTransform, 8f, 40f, 88f, 26f);

                var grade = AddImage("GradeBar", paper.rectTransform, EffectCardFace.GetGradeColor(card.Grade));
                Place(grade.rectTransform, 8f, 118f, 84f, 8f);
            }
        }

        // 카드 몇 장이 겹쳐서 펼쳐진 모습. 포커 카드 그림을 그대로 쓴다.
        private void BuildFan(RectTransform parent)
        {
            if (_pokerDatabase == null)
            {
                return;
            }

            var picks = new[]
            {
                new KeyValuePair<Suit, Rank>(Suit.Diamond, Rank.Ace),
                new KeyValuePair<Suit, Rank>(Suit.Heart, Rank.Seven),
                new KeyValuePair<Suit, Rank>(Suit.Heart, Rank.King),
                new KeyValuePair<Suit, Rank>(Suit.Spade, Rank.Queen)
            };
            float[] angles = { 14f, 5f, -5f, -14f };
            float[] lifts = { 0f, 14f, 14f, 0f };

            for (int i = 0; i < picks.Length; i++)
            {
                Sprite sprite = FindPokerSprite(picks[i].Key, picks[i].Value);
                if (sprite == null)
                {
                    continue;
                }

                var go = new GameObject("FanCard" + i, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.sizeDelta = new Vector2(132f, 184f);
                rect.anchoredPosition = new Vector2(620f + i * 76f, -(965f - lifts[i]));
                rect.localRotation = Quaternion.Euler(0f, 0f, angles[i]);

                // 바깥(투명 판정 판)은 마우스를 받아 기울고, 안쪽 카드 그림은 눌렀을 때 한 바퀴 돈다.
                var hit = go.AddComponent<Image>();
                hit.color = Color.clear;
                var faceGo = new GameObject("Face", typeof(RectTransform));
                faceGo.transform.SetParent(rect, false);
                var faceRect = (RectTransform)faceGo.transform;
                Stretch(faceRect);
                var image = faceGo.AddComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                AddShadow(image, new Color(0f, 0f, 0f, 0.5f), new Vector2(6f, -6f));

                go.AddComponent<UiCardTilt>().Configure(_homeCardTiltDegrees, 0f, 0f);
                var spin = go.AddComponent<UiCardSpin>();
                spin.Initialize(null, faceRect);
                _fanSpins.Add(spin);
            }
        }

        private Sprite FindPokerSprite(Suit suit, Rank rank)
        {
            foreach (var card in _pokerDatabase.Cards)
            {
                if (card.Suit == suit && card.Rank == rank)
                {
                    return card.Sprite;
                }
            }

            return null;
        }

        // 오른쪽의 DUEL 패널: 큰 로고, 소제목, 게임 시작(빨강)과 종료(파랑) 버튼.
        private void BuildPanel(RectTransform parent)
        {
            const float left = 1147f;
            const float top = 144f;
            const float width = 718f;
            const float height = 379f;

            var border = AddImage("PanelBorder", parent, _borderColor);
            Place(border.rectTransform, left, top, width, height);
            var inner = AddImage("PanelInner", border.rectTransform, _panelColor);
            Stretch(inner.rectTransform);
            inner.rectTransform.offsetMin = new Vector2(4f, 4f);
            inner.rectTransform.offsetMax = new Vector2(-4f, -4f);
            if (SetSkin(border, RuneUiKit.LoadBoxSprite(_duelSkinPath, "duel_배경")))
            {
                inner.enabled = false;
                AddShadow(border, _panelShadowColor, new Vector2(_panelShadowCss, -_panelShadowCss) * RuneUiKit.Scale);
            }

            var duelLetters = new List<GameObject>();
            float x = left + 44f;
            foreach (char letter in _duelWord)
            {
                var shadowText = AddText("DuelShadow", parent, 150, _duelShadow, FontStyle.Bold, TextAnchor.MiddleCenter);
                shadowText.text = letter.ToString();
                Place(shadowText.rectTransform, x + 8f, top + 24f, 110f, 170f);
                duelLetters.Add(shadowText.gameObject);

                var text = AddText("Duel", parent, 150, _duelColor, FontStyle.Bold, TextAnchor.MiddleCenter);
                text.text = letter.ToString();
                Place(text.rectTransform, x, top + 16f, 110f, 170f);
                AddOutline(text, new Color(1f, 0.85f, 0.4f, 0.35f), new Vector2(2f, 2f));
                duelLetters.Add(text.gameObject);
                x += 108f;
            }

            PlaceDuelTitle(parent, left, top, duelLetters);

            var title = AddText("PanelTitle", parent, 32, _textColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            title.text = _panelTitle;
            Place(title.rectTransform, left + 44f, top + 206f, 320f, 44f);

            var note = AddText("PanelNote", parent, 18, _mutedColor, FontStyle.Normal, TextAnchor.MiddleRight);
            note.text = _panelNote;
            Place(note.rectTransform, left + width - 44f - 260f, top + 214f, 260f, 30f);

            var start = AddBigButton("StartButton", parent, _redButton, _startLabel, _startSub, StartGame, left + 40f, top + 258f, BigButtonWidth, 100f);
            start.gameObject.AddComponent<UiButtonFx>();
            SkinBigButton(start, RuneUiKit.LoadBoxSprite(_duelSkinPath, "005_2_btn_배경"), _redButtonShadow);

            var quit = AddBigButton("QuitButton", parent, _blueButton, _quitLabel, _quitSub, QuitGame, left + width - 40f - BigButtonWidth, top + 258f, BigButtonWidth, 100f);
            SkinBigButton(quit, RuneUiKit.LoadBoxSprite(_duelSkinPath, "008_2_btn_배경"), _blueButtonShadow);
        }

        // 에셋의 "DUEL" 글자 그림(그림자 포함)을 패널 안 같은 자리에 놓고, 코드로 쓴 글자들은 끈다.
        // 패널 크기가 에셋(540x286)을 무대 배율로 늘린 크기와 같아서 에셋 좌표를 그대로 옮길 수 있다.
        private void PlaceDuelTitle(RectTransform parent, float left, float top, List<GameObject> letters)
        {
            var layers = RuneUiKit.GetLayerRects(_duelSkinPath, "duel-t_글자_DUEL");
            var sprite = layers.Count > 0 ? RuneUiKit.LoadLayerFile(_duelSkinPath, layers[0].File) : null;
            if (sprite == null)
            {
                return;
            }

            var image = AddImage("DuelTitle", parent, Color.white);
            image.sprite = sprite;
            image.raycastTarget = false;
            var rect = layers[0].Image;
            Place(image.rectTransform, left + rect.x * RuneUiKit.Scale, top + rect.y * RuneUiKit.Scale,
                rect.width * RuneUiKit.Scale, rect.height * RuneUiKit.Scale);
            foreach (var letter in letters)
            {
                letter.SetActive(false);
            }
        }

        // 그림 버튼은 아래 두께 판 대신 같은 색의 진한 그림자로 입체감을 낸다.
        private void SkinBigButton(Image face, Sprite sprite, Color shadowColor)
        {
            if (!SetSkin(face, sprite))
            {
                return;
            }

            var edge = face.transform.parent.Find(face.name + "Edge");
            if (edge != null)
            {
                edge.gameObject.SetActive(false);
            }

            AddShadow(face, shadowColor, new Vector2(0f, -_bigButtonShadowCss * RuneUiKit.Scale));
        }

        // 그림이 있으면 Image에 9-slice로 입히고 원래 색 곱하기를 없앤다. 입혔는지 돌려준다.
        private static bool SetSkin(Image image, Sprite sprite)
        {
            if (sprite == null)
            {
                return false;
            }

            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            return true;
        }

        private void BuildRows(RectTransform parent)
        {
            const float left = 1147f;
            const float width = 718f;
            const float height = 112f;

            var solo = BuildRow(parent, "SoloRow", left, 548f, width, height, _difficultyColors[1], _soloSmall, _soloTitle, OpenPractice);
            var pillGo = new GameObject("DifficultyPill", typeof(RectTransform));
            pillGo.transform.SetParent(solo.rectTransform, false);
            var pillRect = (RectTransform)pillGo.transform;
            pillRect.anchorMin = pillRect.anchorMax = pillRect.pivot = new Vector2(1f, 0.5f);
            pillRect.sizeDelta = new Vector2(132f, 48f);
            pillRect.anchoredPosition = new Vector2(-92f, 0f);
            _difficultyPill = pillGo.AddComponent<Image>();
            var pillButton = pillGo.AddComponent<Button>();
            pillButton.targetGraphic = _difficultyPill;
            pillButton.onClick.AddListener(OpenPractice);
            _difficultyText = AddText("PillText", pillRect, 24, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(_difficultyText.rectTransform);
            AddRowIcon(solo.rectTransform, "▶");

            var how = BuildRow(parent, "HowRow", left, 684f, width, height, new Color(0.9f, 0.62f, 0.18f, 1f), _howSmall, _howTitle, OpenHowTo);
            AddPill(how.rectTransform, _howPill, new Color(0.9f, 0.62f, 0.18f, 1f), 160f, -92f,
                RuneUiKit.LoadBoxSprite(_howPillSkinPath, "row-tag_배경"));
            AddRowIcon(how.rectTransform, "?");

            BuildRow(parent, "RecordRow", left, 820f, width, height, new Color(0.35f, 0.42f, 0.4f, 1f), _recordSmall, _recordTitle, null);
        }

        // 왼쪽에 색 띠가 있는 한 줄. 위에 작은 영문, 아래에 큰 제목이 놓인다.
        private Image BuildRow(RectTransform parent, string name, float left, float top, float width, float height, Color accent,
            string small, string title, UnityEngine.Events.UnityAction onClick)
        {
            var border = AddImage(name + "Border", parent, _lineColor);
            Place(border.rectTransform, left, top, width, height);
            var row = AddImage(name, border.rectTransform, _rowColor);
            Stretch(row.rectTransform);
            row.rectTransform.offsetMin = new Vector2(3f, 3f);
            row.rectTransform.offsetMax = new Vector2(-3f, -3f);

            if (onClick != null)
            {
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = row;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
                button.colors = colors;
                button.onClick.AddListener(onClick);
            }
            else
            {
                row.raycastTarget = false;
            }

            var bar = AddImage("Accent", row.rectTransform, accent);
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            bar.rectTransform.sizeDelta = new Vector2(10f, 0f);
            bar.rectTransform.anchoredPosition = Vector2.zero;

            // 에셋 줄 그림에는 테두리가 들어 있고 왼쪽 색 띠가 없다. 줄을 테두리 크기까지 키우고 따로 그린 테두리와 띠는 끈다.
            if (SetSkin(row, RuneUiKit.LoadBoxSprite(_rowSkinPath, "row-btn_배경")))
            {
                border.enabled = false;
                row.rectTransform.offsetMin = Vector2.zero;
                row.rectTransform.offsetMax = Vector2.zero;
                bar.gameObject.SetActive(false);
                AddShadow(row, _rowShadowColor, new Vector2(0f, -_rowShadowCss * RuneUiKit.Scale));
            }

            var smallText = AddText("Small", row.rectTransform, 15, _mutedColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            smallText.text = small;
            PlaceInside(smallText.rectTransform, 40f, 18f, 400f, 24f);
            var titleText = AddText("Title", row.rectTransform, 32, _textColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            titleText.text = title;
            PlaceInside(titleText.rectTransform, 40f, 46f, 440f, 48f);
            return row;
        }

        private void AddPill(RectTransform row, string label, Color color, float width, float rightOffset, Sprite skin)
        {
            var go = new GameObject("Pill", typeof(RectTransform));
            go.transform.SetParent(row, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(width, 48f);
            rect.anchoredPosition = new Vector2(rightOffset, 0f);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            SetSkin(image, skin);
            var text = AddText("Text", rect, 22, new Color(0.12f, 0.08f, 0.02f, 1f), FontStyle.Bold, TextAnchor.MiddleCenter);
            text.text = label;
            Stretch(text.rectTransform);
        }

        private void AddRowIcon(RectTransform row, string glyph)
        {
            var text = AddText("Icon", row, 36, _goldColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            text.text = glyph;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(60f, 60f);
            rect.anchoredPosition = new Vector2(-24f, 0f);
        }

        // ---------- 게임 방법 창 ----------

        private void BuildHowToWindow()
        {
            _howToWindow = new GameObject("HowToWindow", typeof(RectTransform));
            _howToWindow.transform.SetParent(_root, false);
            var rect = (RectTransform)_howToWindow.transform;
            Stretch(rect);
            var dim = _howToWindow.AddComponent<Image>();
            dim.color = new Color(0f, 0.02f, 0.015f, 0.78f);

            var border = AddImage("Border", rect, _borderColor);
            Center(border.rectTransform, new Vector2(1004f, 620f), Vector2.zero);
            var body = AddImage("Body", border.rectTransform, _panelColor);
            Stretch(body.rectTransform);
            body.rectTransform.offsetMin = new Vector2(4f, 4f);
            body.rectTransform.offsetMax = new Vector2(-4f, -4f);

            var title = AddText("Title", body.rectTransform, 40, _goldColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            title.text = _howTitle;
            PlaceInside(title.rectTransform, 48f, 36f, 600f, 56f);

            var text = AddText("Body", body.rectTransform, 26, _textColor, FontStyle.Normal, TextAnchor.UpperLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.text = _howToBody;
            text.lineSpacing = 1.25f;
            PlaceInside(text.rectTransform, 48f, 116f, 900f, 380f);

            var close = AddButton("Close", body.rectTransform, _redButton, _closeLabel, null, CloseHowTo, 26);
            var closeRect = close.rectTransform;
            closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 0f);
            closeRect.sizeDelta = new Vector2(180f, 60f);
            closeRect.anchoredPosition = new Vector2(-40f, 32f);
            close.gameObject.AddComponent<UiButtonFx>();

            _howToWindow.SetActive(false);
        }

        private void OpenHowTo()
        {
            _howToWindow.SetActive(true);
            _howToWindow.transform.SetAsLastSibling();
            _fadeScreen.BringToFront();
        }

        private void CloseHowTo()
        {
            _howToWindow.SetActive(false);
        }

        private void BuildFade()
        {
            _fadeScreen = UiScreenFade.Create(_root, _fadeSeconds);
        }

        // ---------- 요소 만들기 (공통 도구에 맡긴다) ----------

        private Image AddImage(string name, RectTransform parent, Color color)
        {
            return UiBuild.AddImage(name, parent, color);
        }

        private Text AddText(string name, RectTransform parent, int fontSize, Color color, FontStyle style, TextAnchor anchor)
        {
            return UiBuild.AddText(name, parent, _font, fontSize, color, style, anchor);
        }

        private Image AddButton(string name, RectTransform parent, Color color, string label, string sub, UnityEngine.Events.UnityAction onClick, int fontSize)
        {
            return UiBuild.AddButton(name, parent, _font, color, label, fontSize, onClick);
        }

        // 큰 버튼: 아래쪽에 어두운 띠를 깔아 눌러 들어가는 듯한 입체감을 준다. 제목 아래에 작은 영문이 붙는다.
        private Image AddBigButton(string name, RectTransform parent, Color color, string label, string sub, UnityEngine.Events.UnityAction onClick,
            float left, float top, float width, float height)
        {
            var edge = AddImage(name + "Edge", parent, Color.Lerp(color, Color.black, 0.45f));
            Place(edge.rectTransform, left, top + BigButtonDepth, width, height);
            edge.raycastTarget = false;

            var face = AddButton(name, parent, color, label, sub, onClick, 36);
            Place(face.rectTransform, left, top, width, height - BigButtonDepth);
            var text = face.GetComponentInChildren<Text>();
            text.rectTransform.offsetMin = new Vector2(0f, 24f);

            var subText = AddText("Sub", face.rectTransform, 15, new Color(1f, 1f, 1f, 0.8f), FontStyle.Bold, TextAnchor.LowerCenter);
            subText.text = sub;
            Stretch(subText.rectTransform);
            subText.rectTransform.offsetMin = new Vector2(0f, 12f);
            return face;
        }

        private static void AddShadow(Graphic graphic, Color color, Vector2 distance)
        {
            UiBuild.AddShadow(graphic, color, distance);
        }

        private static void AddOutline(Graphic graphic, Color color, Vector2 distance)
        {
            UiBuild.AddOutline(graphic, color, distance);
        }

        private static void Place(RectTransform rect, float left, float top, float width, float height)
        {
            UiBuild.Place(rect, left, top, width, height);
        }

        // 부모의 왼쪽 위를 기준으로 하는 자리. 부모 안에서 안쪽 요소를 놓을 때 쓴다.
        private static void PlaceInside(RectTransform rect, float left, float top, float width, float height)
        {
            UiBuild.Place(rect, left, top, width, height);
        }

        private static void Center(RectTransform rect, Vector2 size, Vector2 offset)
        {
            UiBuild.Center(rect, size, offset);
        }

        private static void Stretch(RectTransform rect)
        {
            UiBuild.Stretch(rect);
        }

        // 덱에서 장수가 가장 많은 문양. 같으면 앞선 문양을 쓴다.
        private static Suit GetTopSuit(IReadOnlyList<EffectCardData> deck)
        {
            var counts = new int[4];
            foreach (var card in deck)
            {
                counts[(int)card.Suit]++;
            }

            int best = 0;
            for (int i = 1; i < counts.Length; i++)
            {
                if (counts[i] > counts[best])
                {
                    best = i;
                }
            }

            return (Suit)best;
        }

        private static int GetLowRank(Rank rank)
        {
            return rank == Rank.Ace ? 1 : (int)rank;
        }
    }
}
