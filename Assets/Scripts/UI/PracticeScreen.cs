using System;
using Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Poker_Card
{
    // AI 연습 화면(프로토타입 Screens.practice). 가운데 캐러셀에서 상대할 AI 난이도 카드를 고르고,
    // 아래에서 올라오는 정보판의 "연습 시작"을 누르면 그 난이도로 전투 씬에 들어간다.
    // 씬에는 이 컴포넌트가 붙은 빈 오브젝트와 카메라만 두고, 화면은 모두 코드가 RuneUI 에셋으로 만든다.
    // 좌표·크기는 프로토타입(1440x810 무대) px이고 무대 배율(4/3)로 늘려 쓴다.
    public class PracticeScreen : MonoBehaviour
    {
        [Serializable]
        private class Difficulty
        {
            [SerializeField] private string _label;
            [SerializeField] private string _dealer;
            [SerializeField] private string _icon;
            [SerializeField] private Color _color;
            [SerializeField] private int _stars;
            [SerializeField, TextArea] private string _description;
            [SerializeField] private string _deckStyle;

            public Difficulty(string label, string dealer, string icon, Color color, int stars, string description, string deckStyle)
            {
                _label = label;
                _dealer = dealer;
                _icon = icon;
                _color = color;
                _stars = stars;
                _description = description;
                _deckStyle = deckStyle;
            }

            public string Label => _label;
            public string Dealer => _dealer;
            public string Icon => _icon;
            public Color Color => _color;
            public int Stars => _stars;
            public string Description => _description;
            public string DeckStyle => _deckStyle;
        }

        [Header("난이도 (프로토타입 DIFFS: 쉬움 · 보통 · 어려움, EnemyDifficulty 순서)")]
        [SerializeField] private Difficulty[] _difficulties =
        {
            new Difficulty("쉬움", "견습 딜러", "♣", new Color(0.184f, 0.639f, 0.42f, 1f), 1,
                "패를 무작위로 고르기도 하는 신입 딜러. 규칙을 익히기에 좋습니다.", "하트 방어형"),
            new Difficulty("보통", "숙련 딜러", "♠", new Color(0.902f, 0.639f, 0.235f, 1f), 2,
                "항상 최적 족보를 만들고 방패와 강타를 적절히 섞어 씁니다.", "스페이드 공격형"),
            new Difficulty("어려움", "카지노 마스터", "◆", new Color(1f, 0.353f, 0.235f, 1f), 3,
                "높은 등급 카드를 우선 드래프트하고 액티브를 공격적으로 사용합니다.", "전설 2장 풀덱"),
        };

        [SerializeField] private int _startHp = 100;
        [SerializeField] private int _maxStars = 3;
        [SerializeField] private string _gameSceneName = "Card";
        [SerializeField] private string _backTabId = "home";
        [SerializeField] private float _fadeSeconds = 0.35f;
        [SerializeField] private float _startDelay = 0.15f;

        [Header("글자")]
        [SerializeField] private string _logoWord = "RUNE DUEL";
        [SerializeField] private string _logoSub = "룬 결투";
        [SerializeField] private string _pageLabel = "AI 연습";
        [SerializeField] private string _backLabel = "◀ 뒤로";
        [SerializeField] private string _heading = "상대할 AI 난이도를 고르세요";
        [SerializeField] private string _hint = "← → 로 이동 · Enter 로 상세";
        [SerializeField] private string _levelFormat = "난이도 · {0}";
        [SerializeField] private string _deckLabel = "덱 성향";
        [SerializeField] private string _starsLabel = "난이도";
        [SerializeField] private string _rulesLabel = "규칙";
        [SerializeField] private string _rulesFormat = "HP {0}";
        [SerializeField] private string _startLabel = "연습 시작";
        [SerializeField] private string _startSub = "PLAY";
        [SerializeField] private string _starOn = "★";
        [SerializeField] private string _starOff = "☆";

        [Header("RuneUI 에셋")]
        [SerializeField] private string _cardPath = "컴포넌트/AI난이도_카드";
        [SerializeField] private string _sheetPath = "컴포넌트/AI난이도_정보판";
        [SerializeField] private string _backButtonPath = "컴포넌트/버튼_작은_보조/기본";
        [SerializeField] private Color _assetColor = new Color(0.902f, 0.639f, 0.235f, 1f);
        [SerializeField] private string[] _recolorLayers = { "pr-ai_배경", "ai-art_배경", "ai-lv_배경" };
        [SerializeField] private string _pillLayer = "ai-lv_배경";

        [Header("배치 (1440 기준 px)")]
        [SerializeField] private Vector2 _backPosCss = new Vector2(40f, 86f);
        [SerializeField] private Vector2 _backSizeCss = new Vector2(72f, 36f);
        [SerializeField] private float _headingLeftCss = 130f;
        [SerializeField] private float _headingFontCss = 26f;
        [SerializeField] private float _hintGapCss = 18f;
        [SerializeField] private float _hintFontCss = 13f;
        [SerializeField] private float _carouselTopCss = 156f;
        [SerializeField] private float _sideOffsetCss = 330f;
        [SerializeField] private float _sideScale = 0.78f;
        [SerializeField] private float _sideTurnDeg = 16f;
        [SerializeField, Range(0f, 1f)] private float _sideAlpha = 0.55f;
        [SerializeField] private float _slideSeconds = 0.5f;
        [SerializeField] private Vector4 _slideEase = new Vector4(0.2f, 1f, 0.3f, 1f);
        [SerializeField] private float _bobCss = 10f;
        [SerializeField] private float _bobSeconds = 3f;
        [SerializeField] private float _tiltDeg = 14f;
        [SerializeField] private float _tiltFollow = 10f;
        [SerializeField] private float _dotsTopCss = 564f;
        [SerializeField] private float _dotSizeCss = 12f;
        [SerializeField] private float _dotOnWidthCss = 34f;
        [SerializeField] private float _dotGapCss = 8f;
        [SerializeField] private float _dotSeconds = 0.3f;
        [SerializeField] private float _sheetLeftCss = 110f;
        [SerializeField] private float _sheetClosedDropCss = 140f;
        [SerializeField] private float _sheetSeconds = 0.45f;
        [SerializeField] private Vector4 _sheetEase = new Vector4(0.2f, 1.2f, 0.3f, 1f);
        [SerializeField] private float _sheetAutoOpenDelay = 0.45f;
        [SerializeField] private float _burstDelay = 0.25f;
        [SerializeField] private float _burstLiftCss = 100f;
        [SerializeField] private int _burstCount = 16;
        [SerializeField] private float _burstSpeed = 140f;

        [Header("색 (프로토타입 :root)")]
        [SerializeField] private Color _backInner = new Color(0.07f, 0.27f, 0.2f, 1f);
        [SerializeField] private Color _backOuter = new Color(0.01f, 0.06f, 0.045f, 1f);
        [SerializeField] private Color _textColor = new Color(0.957f, 0.945f, 0.91f, 1f);
        [SerializeField] private Color _mutedColor = new Color(0.624f, 0.796f, 0.722f, 1f);
        [SerializeField] private Color _inkColor = new Color(0.067f, 0.067f, 0.067f, 1f);
        [SerializeField] private Color _starColor = new Color(0.902f, 0.639f, 0.235f, 1f);
        [SerializeField] private Color _lineColor = new Color(0.118f, 0.353f, 0.278f, 1f);
        [SerializeField] private Color _goldColor = new Color(1f, 0.878f, 0.541f, 1f);
        [SerializeField] private Color _headingShadow = new Color(0.016f, 0.078f, 0.059f, 1f);
        [SerializeField] private Color _grayButton = new Color(0.247f, 0.298f, 0.278f, 1f);

        private sealed class CardView
        {
            public RectTransform Rect;
            public RectTransform Body;
            public CanvasGroup Group;
            public float Offset;
        }

        private RectTransform _root;
        private RectTransform _stage;
        private Font _font;
        private UiScreenFade _fade;
        private UiFxSpawner _spawner;
        private CardView[] _cards;
        private RectTransform[] _dots;
        private float[] _dotWidths;
        private RectTransform _sheet;
        private Text _sheetLevel;
        private Text _sheetDealer;
        private Text _sheetDescription;
        private Text _sheetDeck;
        private Text _sheetStars;
        private int _current = 1;
        private float _slideClock;
        private float _slideFrom;
        private float _shown;
        private bool _open;
        private float _sheetClock;
        private float _sheetFrom;
        private float _sheetK;
        private float _clock;
        private float _burstAt = -1f;
        private float _autoOpenAt;
        private Vector2 _tilt;

        private float S => RuneUiKit.Scale;

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (GameSession.HasDifficulty)
            {
                _current = Mathf.Clamp((int)GameSession.Difficulty, 0, _difficulties.Length - 1);
            }

            _shown = _current;
            _slideClock = _slideSeconds;
            EnsureEventSystem();
            _root = UiBuild.CreateCanvas(transform, "PracticeCanvas");
            UiBuild.BuildBackdrop(_root, _font, _backInner, _backOuter);

            var stageGo = new GameObject("Stage", typeof(RectTransform));
            stageGo.transform.SetParent(_root, false);
            _stage = (RectTransform)stageGo.transform;
            UiBuild.Center(_stage, new Vector2(UiBuild.StageWidth, UiBuild.StageHeight), Vector2.zero);

            BuildHeader();
            BuildCarousel();
            BuildDots();
            BuildSheet();
            UiLobbyChrome.BuildTopBar(_stage, _font, _logoWord, _logoSub, _pageLabel, null, null);
            UiLobbyChrome.BuildTabBar(_stage, _font, _backTabId, id => _fade.GoTo(UiLobbyChrome.GetSceneName(id)));
            _spawner = UiFxSpawner.Create(_stage, _font);
            _fade = UiScreenFade.Create(_root, _fadeSeconds);

            ShowInfo();
            _autoOpenAt = _sheetAutoOpenDelay;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _clock += dt;
            float fit = Mathf.Min(_root.rect.width / UiBuild.StageWidth, _root.rect.height / UiBuild.StageHeight);
            _stage.localScale = Vector3.one * fit;

            if (_autoOpenAt > 0f && _clock >= _autoOpenAt)
            {
                _autoOpenAt = 0f;
                SetOpen(true);
            }

            if (_burstAt >= 0f && _clock >= _burstAt)
            {
                _burstAt = -1f;
                PlayBurst();
            }

            HandleKeys();
            TickCarousel(dt);
            TickDots(dt);
            TickSheet(dt);
        }

        // ---------- 입력 ----------

        private void HandleKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _fade.IsLeaving)
            {
                return;
            }

            if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                Select(_current - 1);
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                Select(_current + 1);
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                if (_open)
                {
                    StartPractice();
                }
                else
                {
                    SetOpen(true);
                }
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                GoBack();
            }
        }

        private void Select(int index)
        {
            index = Mathf.Clamp(index, 0, _difficulties.Length - 1);
            if (index == _current)
            {
                return;
            }

            _current = index;
            _slideFrom = _shown;
            _slideClock = 0f;
            GameAudio.Play(SoundId.UiWhoosh);
            _burstAt = _clock + _burstDelay;
            ShowInfo();
        }

        // 가운데 카드를 다시 누르면 정보판을 열고 닫고, 옆 카드를 누르면 그 카드로 옮긴다.
        private void OnCardClicked(int index)
        {
            if (index == _current)
            {
                SetOpen(!_open);
            }
            else
            {
                Select(index);
            }
        }

        private void SetOpen(bool open)
        {
            if (_open == open)
            {
                return;
            }

            GameAudio.Play(open ? SoundId.UiOpen : SoundId.UiWhoosh);
            _open = open;
            _sheetFrom = _sheetK;
            _sheetClock = 0f;
        }

        private void StartPractice()
        {
            if (_fade.IsLeaving)
            {
                return;
            }

            GameAudio.Play(SoundId.UiConfirm);
            GameSession.Difficulty = (EnemyDifficulty)_current;
            GameSession.ResumeBattle = false;
            _autoOpenAt = 0f;
            Invoke(nameof(LeaveToBattle), _startDelay);
        }

        private void LeaveToBattle()
        {
            _fade.GoTo(_gameSceneName);
        }

        private void GoBack()
        {
            _fade.GoTo(UiLobbyChrome.GetSceneName(_backTabId));
        }

        // ---------- 움직임 ----------

        // 프로토타입 lay(): 가운데는 그대로, 옆 카드는 330px 떨어져 0.78배·16° 돌고 흐려진다. 0.5초 동안 미끄러지듯 옮긴다.
        private void TickCarousel(float dt)
        {
            _slideClock += dt;
            float k = UiEase.CubicBezier(_slideEase.x, _slideEase.y, _slideEase.z, _slideEase.w, Mathf.Clamp01(_slideClock / _slideSeconds));
            _shown = Mathf.LerpUnclamped(_slideFrom, _current, _slideClock >= _slideSeconds ? 1f : k);

            UpdateTilt(dt);
            float bob = -_bobCss * S * 0.5f * (1f - Mathf.Cos(_clock / _bobSeconds * Mathf.PI * 2f));
            int order = 0;
            for (int distance = _cards.Length; distance >= 0; distance--)
            {
                for (int i = 0; i < _cards.Length; i++)
                {
                    if (Mathf.Abs(i - _current) == distance)
                    {
                        _cards[i].Rect.SetSiblingIndex(order++);
                    }
                }
            }

            for (int i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                float o = i - _shown;
                float side = Mathf.Clamp01(Mathf.Abs(o));
                card.Rect.anchoredPosition = new Vector2(o * _sideOffsetCss * S, 0f);
                card.Rect.localScale = Vector3.one * Mathf.Lerp(1f, _sideScale, side);
                card.Group.alpha = Mathf.Lerp(1f, _sideAlpha, side);

                bool current = i == _current;
                float turn = -o * _sideTurnDeg;
                var tilt = current ? _tilt : Vector2.zero;
                card.Body.localRotation = Quaternion.Euler(-tilt.y * _tiltDeg, turn + tilt.x * _tiltDeg, 0f);
                card.Body.anchoredPosition = new Vector2(0f, current ? bob : 0f);
            }
        }

        // 가운데 카드만 마우스를 따라 최대 14°까지 3D로 기운다(프로토타입 bindTilt3D). 밖으로 나가면 천천히 돌아온다.
        private void UpdateTilt(float dt)
        {
            var target = Vector2.zero;
            var mouse = Mouse.current;
            var rect = _cards[_current].Rect;
            if (mouse != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, mouse.position.ReadValue(), null, out var local)
                && rect.rect.Contains(local))
            {
                target = new Vector2(local.x / rect.rect.width * 2f, local.y / rect.rect.height * 2f);
            }

            _tilt = Vector2.Lerp(_tilt, target, 1f - Mathf.Exp(-_tiltFollow * dt));
        }

        private void TickDots(float dt)
        {
            float step = (_dotOnWidthCss - _dotSizeCss) * S * dt / _dotSeconds;
            float total = 0f;
            for (int i = 0; i < _dots.Length; i++)
            {
                float target = (i == _current ? _dotOnWidthCss : _dotSizeCss) * S;
                _dotWidths[i] = Mathf.MoveTowards(_dotWidths[i], target, step);
                total += _dotWidths[i];
            }

            total += _dotGapCss * S * (_dots.Length - 1);
            float x = UiBuild.StageWidth * 0.5f - total * 0.5f;
            for (int i = 0; i < _dots.Length; i++)
            {
                UiBuild.Place(_dots[i], x, _dotsTopCss * S, _dotWidths[i], _dotSizeCss * S);
                _dots[i].GetComponent<Image>().color = Color.Lerp(_lineColor, _goldColor,
                    Mathf.InverseLerp(_dotSizeCss * S, _dotOnWidthCss * S, _dotWidths[i]));
                x += _dotWidths[i] + _dotGapCss * S;
            }
        }

        // 닫혀 있으면 140px 내려가 손잡이와 제목 줄만 보인다. 0.45초 동안 살짝 튀며 올라온다.
        private void TickSheet(float dt)
        {
            _sheetClock += dt;
            float k = UiEase.CubicBezier(_sheetEase.x, _sheetEase.y, _sheetEase.z, _sheetEase.w, Mathf.Clamp01(_sheetClock / _sheetSeconds));
            _sheetK = Mathf.LerpUnclamped(_sheetFrom, _open ? 1f : 0f, _sheetClock >= _sheetSeconds ? 1f : k);
            float top = UiBuild.StageHeight - UiLobbyChrome.TabBarHeight - _sheet.rect.height;
            _sheet.anchoredPosition = new Vector2(_sheetLeftCss * S, -(top + (1f - _sheetK) * _sheetClosedDropCss * S));
        }

        private void PlayBurst()
        {
            var color = _difficulties[_current].Color;
            var position = _spawner.ToLocal(_cards[_current].Rect) + Vector2.up * _burstLiftCss * S;
            _spawner.Burst(position, new[] { color, Color.white }, _burstCount, _burstSpeed);
        }

        // ---------- 만들기 ----------

        private void BuildHeader()
        {
            float top = _backPosCss.y * S;
            var back = UiBuild.AddButton("Back", _stage, _font, _grayButton, _backLabel, Mathf.RoundToInt(_hintFontCss * S), GoBack);
            UiBuild.Place(back.rectTransform, _backPosCss.x * S, top, _backSizeCss.x * S, _backSizeCss.y * S);
            if (SetSkin(back, RuneUiKit.LoadBoxSprite(_backButtonPath, "btn_배경")))
            {
                UiBuild.SetButtonColors(back.GetComponent<Button>(), Color.white);
            }

            var heading = UiBuild.AddText("Heading", _stage, _font, Mathf.RoundToInt(_headingFontCss * S), _textColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            heading.text = _heading;
            heading.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiBuild.AddShadow(heading, _headingShadow, new Vector2(3f, -3f) * S);
            UiBuild.Place(heading.rectTransform, _headingLeftCss * S, top, heading.preferredWidth, _backSizeCss.y * S);

            var hint = UiBuild.AddText("Hint", _stage, _font, Mathf.RoundToInt(_hintFontCss * S), _mutedColor, FontStyle.Normal, TextAnchor.MiddleLeft);
            hint.text = _hint;
            hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiBuild.Place(hint.rectTransform, _headingLeftCss * S + heading.preferredWidth + _hintGapCss * S, top, hint.preferredWidth, _backSizeCss.y * S);
        }

        private void BuildCarousel()
        {
            var probe = RuneUiKit.Build(_cardPath, _stage);
            var size = probe.Size;
            Destroy(probe.Root.gameObject);

            var holderGo = new GameObject("Carousel", typeof(RectTransform));
            holderGo.transform.SetParent(_stage, false);
            var holder = (RectTransform)holderGo.transform;
            UiBuild.Place(holder, UiBuild.StageWidth * 0.5f - size.x * 0.5f, _carouselTopCss * S, size.x, size.y);

            _cards = new CardView[_difficulties.Length];
            for (int i = 0; i < _difficulties.Length; i++)
            {
                _cards[i] = BuildCard(holder, size, i);
            }
        }

        private CardView BuildCard(RectTransform holder, Vector2 size, int index)
        {
            var info = _difficulties[index];
            var go = new GameObject("AiCard_" + info.Label, typeof(RectTransform));
            go.transform.SetParent(holder, false);
            var rect = (RectTransform)go.transform;
            UiBuild.Stretch(rect);

            // 누를 자리는 기울지 않는 바깥 상자가 받고, 그림은 안쪽 상자가 기울고 흔들린다.
            var hit = go.AddComponent<Image>();
            hit.color = Color.clear;
            var button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => OnCardClicked(index));

            var bodyGo = new GameObject("Body", typeof(RectTransform));
            bodyGo.transform.SetParent(rect, false);
            var body = (RectTransform)bodyGo.transform;
            UiBuild.Stretch(body);

            var part = RuneUiKit.Build(_cardPath, body);
            part.Root.anchoredPosition = Vector2.zero;
            foreach (var layer in part.Layers)
            {
                if (layer.IsText)
                {
                    layer.Image.gameObject.SetActive(false);
                    continue;
                }

                // 난이도 알약은 9-slice 여백이 알약보다 커서 조각나 보인다. 원래 그림 그대로 늘린다.
                if (layer.File.Contains(_pillLayer))
                {
                    layer.Image.type = Image.Type.Simple;
                }

                foreach (var key in _recolorLayers)
                {
                    if (layer.File.Contains(key))
                    {
                        layer.Image.sprite = UiSpriteRecolor.Recolor(layer.Image.sprite, _assetColor, info.Color);
                    }
                }
            }

            var icon = AddLayerText(part, "span_글자", 120f, Color.white, FontStyle.Bold);
            icon.text = info.Icon;
            UiBuild.AddShadow(icon, new Color(0f, 0f, 0f, 0.3f), new Vector2(5f, -5f) * S);
            AddLayerText(part, "ai-lv_글자", 18f, Color.white, FontStyle.Bold).text = info.Label;
            AddLayerText(part, "h3_글자", 26f, _inkColor, FontStyle.Bold).text = info.Dealer;
            var stars = AddLayerText(part, "stars_글자", 20f, _starColor, FontStyle.Normal);
            stars.text = StarText(info.Stars);
            UiBuild.AddShadow(stars, _inkColor, new Vector2(1f, -1f) * S);

            return new CardView { Rect = rect, Body = body, Group = go.AddComponent<CanvasGroup>() };
        }

        private void BuildDots()
        {
            _dots = new RectTransform[_difficulties.Length];
            _dotWidths = new float[_difficulties.Length];
            for (int i = 0; i < _dots.Length; i++)
            {
                int index = i;
                var dot = UiBuild.AddButton("Dot" + i, _stage, _font, Color.white, string.Empty, 1, () => Select(index));
                _dots[i] = dot.rectTransform;
                _dotWidths[i] = (i == _current ? _dotOnWidthCss : _dotSizeCss) * S;
            }
        }

        private void BuildSheet()
        {
            // 닫힌 정보판은 탭 줄 뒤로 내려가 손잡이 줄만 보여야 한다. 탭 줄 위까지만 보이는 틀 안에 넣어 아랫부분을 잘라 낸다.
            var clipGo = new GameObject("SheetClip", typeof(RectTransform));
            clipGo.transform.SetParent(_stage, false);
            var clip = (RectTransform)clipGo.transform;
            UiBuild.Place(clip, 0f, 0f, UiBuild.StageWidth, UiBuild.StageHeight - UiLobbyChrome.TabBarHeight);
            clipGo.AddComponent<RectMask2D>();

            var part = RuneUiKit.Build(_sheetPath, clip);
            _sheet = part.Root;
            foreach (var layer in part.Layers)
            {
                if (layer.IsText)
                {
                    layer.Image.gameObject.SetActive(false);
                }
            }

            _sheetLevel = AddLayerText(part, "small_글자_난이도 ·", 13f, Color.white, FontStyle.Bold);
            _sheetDealer = AddLayerText(part, "h3_글자", 26f, _textColor, FontStyle.Bold);
            _sheetDescription = AddLayerText(part, "p_글자", 13f, _mutedColor, FontStyle.Normal);
            AddLayerText(part, "small_글자_덱 성향", 11f, _mutedColor, FontStyle.Normal).text = _deckLabel;
            _sheetDeck = AddLayerText(part, "b_글자_스페이드", 15f, _textColor, FontStyle.Bold);
            AddLayerText(part, "010_4_small_글자", 11f, _mutedColor, FontStyle.Normal).text = _starsLabel;
            _sheetStars = AddLayerText(part, "011_4_b_글자", 15f, _starColor, FontStyle.Bold);
            AddLayerText(part, "small_글자_규칙", 11f, _mutedColor, FontStyle.Normal).text = _rulesLabel;
            AddLayerText(part, "b_글자_HP", 15f, _textColor, FontStyle.Bold).text = string.Format(_rulesFormat, _startHp);
            AddLayerText(part, "b_글자_연습 시작", 24f, Color.white, FontStyle.Bold).text = _startLabel;
            AddLayerText(part, "small_글자_PLAY", 10f, Color.white, FontStyle.Bold).text = _startSub;

            MakeClickable(part.Find("pgo_btn"), StartPractice);
            MakeClickable(part.Find("pr-grab"), () => SetOpen(!_open));
        }

        private void ShowInfo()
        {
            var info = _difficulties[_current];
            _sheetLevel.text = string.Format(_levelFormat, info.Label);
            _sheetLevel.color = info.Color;
            _sheetDealer.text = info.Dealer;
            _sheetDescription.text = info.Description;
            _sheetDeck.text = info.DeckStyle;
            _sheetStars.text = StarText(info.Stars);
            _sheetStars.color = info.Color;
        }

        private string StarText(int stars)
        {
            var text = string.Empty;
            for (int i = 0; i < _maxStars; i++)
            {
                text += i < stars ? _starOn : _starOff;
            }

            return text;
        }

        // 에셋 글자 겹 자리(요소 영역)에 우리 글자를 놓는다. 글자는 난이도마다 바뀌므로 그림 대신 글꼴로 쓴다.
        private Text AddLayerText(RuneUiKit.Part part, string key, float sizeCss, Color color, FontStyle style)
        {
            var layer = part.Find(key);
            var text = UiBuild.AddText("Text_" + key, part.Root, _font, Mathf.RoundToInt(sizeCss * S), color, style, TextAnchor.MiddleLeft);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (layer == null)
            {
                return text;
            }

            // 부품 가운데에 놓인 글자(카드의 이름·별 등)는 가운데 정렬해야 글자 길이가 바뀌어도 가운데에 남는다.
            var box = layer.Box;
            bool centered = Mathf.Abs(box.center.x - part.Size.x * 0.5f) < 2f * S;
            text.alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            UiBuild.Place(text.rectTransform, box.x, box.y, box.width, box.height);
            return text;
        }

        private static void MakeClickable(RuneUiKit.Layer layer, UnityEngine.Events.UnityAction onClick)
        {
            if (layer == null)
            {
                return;
            }

            layer.Image.raycastTarget = true;
            var button = layer.Image.gameObject.AddComponent<Button>();
            button.targetGraphic = layer.Image;
            UiBuild.SetButtonColors(button, Color.white);
            button.onClick.AddListener(onClick);
        }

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

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
