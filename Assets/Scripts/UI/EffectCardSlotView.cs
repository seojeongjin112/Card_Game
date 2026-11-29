using System;
using Core;
using Effect_Card;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poker_Card
{
    // 효과 카드 한 장을 보여 주는 슬롯. 디자인 에셋이 있으면 카드 그림(EffectCardFace)을 슬롯 크기에 맞춰 띄우고, 없으면 글자 상자로 보여 준다.
    // 위치·크기 연출(흔들림, 호버, 날아오기, 강조)은 모두 이 클래스가 한곳에서 합쳐서 적용한다.
    [RequireComponent(typeof(Button))]
    public class EffectCardSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private Text _label;
        [SerializeField] private string _cardFormat = "[{0}] {1}\n{2}";
        [SerializeField] private string _emptyText = "빈 슬롯";
        [SerializeField] private string[] _gradeLabels = { "일반", "희귀", "영웅", "전설" };
        [SerializeField] private Color[] _gradeColors =
        {
            new Color(0.75f, 0.75f, 0.75f, 1f),
            new Color(0.45f, 0.7f, 1f, 1f),
            new Color(0.75f, 0.5f, 1f, 1f),
            new Color(1f, 0.8f, 0.3f, 1f)
        };
        [SerializeField] private Color _emptyColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        [SerializeField] private Color _dimmedTint = new Color(0.5f, 0.5f, 0.5f, 1f);
        [SerializeField] private float _selectedScale = 1.08f;

        [Header("카드 그림 (RuneUI 에셋)")]
        [SerializeField] private string _hiddenArtPath = "컴포넌트/상대_효과카드/비공개_뒷면";
        [SerializeField] private string _artActiveLabel = "액티브";
        [SerializeField] private string _artPassiveLabel = "패시브";
        [SerializeField] private string[] _artGradeLetters = { "C", "R", "E", "L" };
        [SerializeField] private Color _artDimmedTint = new Color(0.6f, 0.6f, 0.6f, 1f);
        [SerializeField] private Color _artGrayTint = new Color(0.55f, 0.55f, 0.55f, 1f);
        [SerializeField] private float _tagHeightFactor = 0.13f;
        [SerializeField] private float _tagFontFactor = 0.07f;
        [SerializeField] private float _tagPaddingFactor = 0.08f;
        [SerializeField] private Color _tagColor = new Color(0.067f, 0.067f, 0.067f, 1f);
        [SerializeField] private Color _tagTextColor = Color.white;

        [Header("상태 모양 (프로토타입 cards.css: 손패 카드 126x176 기준 px)")]
        [SerializeField] private float _protoCardWidthCss = 126f;
        [SerializeField] private Color _readyTagColor = new Color(0.239f, 1f, 0.584f, 1f);
        [SerializeField] private Color _readyTagTextColor = new Color(0.067f, 0.067f, 0.067f, 1f);
        [SerializeField] private Color _usedNowTagColor = new Color(0.165f, 0.42f, 0.741f, 1f);
        [SerializeField] private Color _usedNowTagTextColor = Color.white;
        [SerializeField] private Color _passiveTagColor = Color.white;
        [SerializeField] private Color _passiveTagTextColor = new Color(0.067f, 0.067f, 0.067f, 1f);
        [SerializeField] private Color _readyRingColor = new Color(0.239f, 1f, 0.584f, 1f);
        [SerializeField] private float _readyRingCss = 3f;
        [SerializeField] private Color _tagPulseColor = new Color(1f, 0.8f, 0.2f, 1f);
        [SerializeField] private float _tagPulseCss = 5f;
        [SerializeField] private float _tagPulseSeconds = 1.4f;
        [SerializeField, Range(0f, 1f)] private float _coolingAlpha = 0.65f;
        [SerializeField, Range(0f, 1f)] private float _ghostAlpha = 0.25f;
        [SerializeField] private float _revealSeconds = 0.6f;

        [Header("쿨타임·봉인 덮개 (cdov: 모래시계 40px, 2px 간격, 18px 흰 글자 배지)")]
        [SerializeField] private string _hourglassPath = "아이콘";
        [SerializeField] private string _hourglassFile = "모래시계";
        [SerializeField] private float _hourglassCss = 40f;
        [SerializeField] private float _overlayGapCss = 2f;
        [SerializeField] private float _badgeHeightCss = 30f;
        [SerializeField] private float _badgePaddingCss = 20f;
        [SerializeField] private float _badgeFontCss = 18f;
        [SerializeField] private float _hourglassFlipSeconds = 2f;
        [SerializeField] private string _cooldownFormat = "{0}턴";
        [SerializeField] private string _sealedText = "봉인";
        [SerializeField] private string _coolBadgeSkinPath = "컴포넌트/손패_효과카드/쿨타임";
        [SerializeField] private string _coolBadgeSkinLayer = "014_2_b_배경";
        [SerializeField] private string _sealSkinPath = "컴포넌트/손패_효과카드_패시브/봉인";
        [SerializeField] private string _sealCoverLayer = "013_1_cdov_배경";
        [SerializeField] private string _sealBadgeLayer = "014_2_b_배경";
        [SerializeField] private Color _coolBadgeColor = new Color(0.067f, 0.067f, 0.067f, 1f);
        [SerializeField] private Color _sealBadgeColor = new Color(0.49f, 0.298f, 0.769f, 1f);
        [SerializeField] private Color _sealCoverColor = new Color(0.49f, 0.298f, 0.769f, 0.55f);

        [SerializeField] private float _spotlightDimAlpha = 0.3f;
        [SerializeField] private float _spotlightScale = 1.12f;

        [SerializeField] private float _spotlightGrayAmount = 0.7f;

        [Header("장착해서 날아오는 연출 (프로토타입 equip / newF)")]
        [SerializeField] private float _arriveDuration = 0.52f;
        [SerializeField] private float _arriveStartScale = 1.1f;
        [SerializeField] private float _arriveStartAlpha = 0.4f;
        [SerializeField] private Vector4 _arriveEase = new Vector4(0.2f, 1.1f, 0.4f, 1f);
        [SerializeField] private float _glowDuration = 1f;
        [SerializeField, Range(0f, 1f)] private float _glowHoldUntil = 0.6f;
        [SerializeField] private Color _glowColor = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private Vector2 _glowDistance = new Vector2(5f, 5f);

        [Header("흔들림과 호버 (프로토타입 sway / hover, 1440x810 값을 1920x1080으로 환산)")]
        [SerializeField] private float _swayAmplitude = 6.7f;
        [SerializeField] private float _swayPeriod = 3.6f;
        [SerializeField] private float _swayPhasePerIndex = 0.3f;
        [SerializeField] private float _hoverSeconds = 0.15f;
        [SerializeField] private int _hoverSortingOrder = 1;

        private int _index;
        private CanvasGroup _group;
        private Outline _glow;
        private Canvas _hoverCanvas;
        private Vector3 _arriveOffset;
        private float _arriveTime;
        private bool _arriving;
        private bool _grayed;
        private Color _baseBackground;
        private Color _labelColor;

        private RectTransform _artHolder;
        private EffectCardFace _artFace;
        private RuneUiKit.Part _hiddenArt;
        private Image _tag;
        private StatusLook _look;
        private bool _ghost;
        private float _revealAge = -1f;
        private float _fanRotation;
        private bool _tagsHidden;
        private Image _overlay;
        private Image _hourglass;
        private Image _badge;
        private Text _badgeText;
        private Sprite _coolBadgeSprite;
        private Sprite _sealBadgeSprite;
        private Sprite _sealCoverSprite;
        private Outline _readyRing;
        private Outline _tagPulse;
        private CanvasGroup _faceGroup;
        private Text _tagText;
        private bool _visualsHidden;
        private bool _artDimmed;
        private Vector2 _artLaidOutFor;

        private bool _selected;
        private SpotlightState _spotlight;
        private bool _hasCard;
        private bool _hovered;
        private float _hoverK;
        private bool _swayEnabled;
        private float _swayClock;
        private float _hoverLift;
        private float _hoverScale = 1f;

        private Vector3 _restPosition;
        private Vector3 _lastAppliedPosition;
        private bool _hasApplied;

        public enum SpotlightState
        {
            Normal,
            Lit,
            Dimmed
        }

        public event Action<int> Clicked;

        private void Awake()
        {
            // 호버로 커진 카드가 이웃 카드 위로 올라오도록 따로 정렬할 수 있는 캔버스를 둔다. 평소에는 아무것도 바꾸지 않는다.
            _hoverCanvas = gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<GraphicRaycaster>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(HandleClick);
            _hovered = false;
            _hoverK = 0f;
        }

        public void Initialize(int index)
        {
            _index = index;
        }

        // 손패와 상대 칸이 같은 슬롯을 쓰되 프로토타입처럼 다른 세기로 움직이게 한다.
        // 카드가 가운데로 날아가 있는 동안 제자리는 흐릿한 자국만 남긴다(프로토타입 opacity .25).
        public void SetGhost(bool ghost)
        {
            EnsureGroup();
            _ghost = ghost;
            _group.alpha = ghost ? _ghostAlpha : _spotlight == SpotlightState.Dimmed ? _spotlightDimAlpha : 1f;
        }

        // 상대가 쓴 카드가 옆으로 누워 있다가 세워지며 드러난다(프로토타입 revealC: rotateY 90° → 0, 0.6초).
        public void PlayReveal()
        {
            _revealAge = 0f;
        }

        // 부채꼴 자리의 기울기(도, 시계 방향 +). 호버하면 프로토타입처럼 똑바로 선다.
        public void SetFanRotation(float degrees)
        {
            _fanRotation = degrees;
        }

        // 상대 카드처럼 작게 보이는 곳은 프로토타입도 태그를 숨긴다(.fan.op .ec-tag).
        public void SetTagsVisible(bool visible)
        {
            _tagsHidden = !visible;
        }

        public void ConfigureMotion(bool sway, float hoverLift, float hoverScale)
        {
            _swayEnabled = sway;
            _hoverLift = hoverLift;
            _hoverScale = hoverScale;
        }

        // 프로토타입 cardState와 같은 갈래. 태그 색, 초록 테두리, 쿨타임·봉인 덮개를 이 값 하나로 정한다.
        public enum StatusLook
        {
            None,
            Ready,
            UsedNow,
            Passive,
            Cooling,
            Sealed
        }

        // Show 뒤에 부른다. cooldownTurns는 Cooling일 때 배지에 쓰는 남은 턴이다.
        public void SetStatusLook(StatusLook look, int cooldownTurns)
        {
            if (_tag == null || !_artHolder.gameObject.activeSelf)
            {
                return;
            }

            _look = look;
            _tag.color = look == StatusLook.Ready ? _readyTagColor : look == StatusLook.UsedNow ? _usedNowTagColor
                : look == StatusLook.Passive ? _passiveTagColor : _tagColor;
            _tagText.color = look == StatusLook.Ready ? _readyTagTextColor : look == StatusLook.UsedNow ? _usedNowTagTextColor
                : look == StatusLook.Passive ? _passiveTagTextColor : _tagTextColor;

            SetReadyRing(look == StatusLook.Ready);
            EnsureTagPulse();
            _tagPulse.effectColor = Color.clear;
            if (_artFace != null)
            {
                EnsureFaceGroup();
                _faceGroup.alpha = look == StatusLook.Cooling ? _coolingAlpha : 1f;
            }

            bool covered = look == StatusLook.Cooling || look == StatusLook.Sealed;
            if (!covered)
            {
                if (_overlay != null)
                {
                    _overlay.gameObject.SetActive(false);
                }

                return;
            }

            EnsureOverlay();
            _overlay.gameObject.SetActive(true);
            _overlay.transform.SetAsLastSibling();
            bool sealedLook = look == StatusLook.Sealed;
            _overlay.color = sealedLook ? (_sealCoverSprite != null ? Color.white : _sealCoverColor) : Color.clear;
            _hourglass.gameObject.SetActive(!sealedLook && _hourglass.sprite != null);
            _badge.sprite = sealedLook ? _sealBadgeSprite : _coolBadgeSprite;
            _badge.color = _badge.sprite != null ? Color.white : sealedLook ? _sealBadgeColor : _coolBadgeColor;
            _badgeText.text = sealedLook ? _sealedText : string.Format(_cooldownFormat, cooldownTurns);
            LayoutOverlay();
        }

        // 슬롯은 다른 카드로 다시 쓰이므로 매번 기본 모양으로 되돌린 뒤 호출한 쪽이 다시 정한다.
        private void ResetStatusLook()
        {
            _look = StatusLook.None;
            if (_tag != null)
            {
                _tag.color = _tagColor;
                _tagText.color = _tagTextColor;
            }

            if (_tagPulse != null)
            {
                _tagPulse.effectColor = Color.clear;
            }

            SetReadyRing(false);
            if (_faceGroup != null)
            {
                _faceGroup.alpha = 1f;
            }

            if (_overlay != null)
            {
                _overlay.gameObject.SetActive(false);
            }
        }

        // 프로토타입 손패 카드 1px이 우리 카드 그림 무대에서 몇 단위인지.
        private float CssToArt => EffectCardFace.ArtSize.x / _protoCardWidthCss;

        // 초록 테두리(0 0 0 3px)는 카드 바탕 겹에 Outline을 달아 그린다. 카드가 바뀌면 그림이 새로 만들어지므로 매번 대상을 확인한다.
        private void SetReadyRing(bool on)
        {
            var frame = _artFace != null && _artFace.gameObject.activeSelf ? _artFace.FrameGraphic : null;
            if (_readyRing != null && (frame == null || _readyRing.gameObject != frame.gameObject))
            {
                _readyRing.effectColor = Color.clear;
                _readyRing = null;
            }

            if (!on || frame == null)
            {
                if (_readyRing != null)
                {
                    _readyRing.effectColor = Color.clear;
                }

                return;
            }

            if (_readyRing == null)
            {
                _readyRing = frame.gameObject.AddComponent<Outline>();
            }

            float relative = frame.transform.lossyScale.x / Mathf.Max(0.0001f, _artHolder.lossyScale.x);
            float distance = _readyRingCss * CssToArt / Mathf.Max(0.0001f, relative);
            _readyRing.effectDistance = new Vector2(distance, distance);
            _readyRing.effectColor = _readyRingColor;
        }

        // "사용 가능" 태그가 1.4초마다 금색 테두리로 깜빡인다(프로토타입 ready 키프레임).
        private void EnsureTagPulse()
        {
            if (_tagPulse != null)
            {
                return;
            }

            _tagPulse = _tag.gameObject.AddComponent<Outline>();
            _tagPulse.effectColor = Color.clear;
        }

        private void EnsureFaceGroup()
        {
            if (_faceGroup == null || _faceGroup.gameObject != _artFace.gameObject)
            {
                _faceGroup = _artFace.GetComponent<CanvasGroup>();
                if (_faceGroup == null)
                {
                    _faceGroup = _artFace.gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        // 덮개는 카드 그림 무대 위에 두어 카드와 함께 커지고 줄어든다. 모래시계와 배지는 세로로 가운데 정렬한다.
        private void EnsureOverlay()
        {
            if (_overlay != null)
            {
                return;
            }

            var art = EffectCardFace.ArtSize;
            _overlay = UiBuild.AddImage("StatusCover", _artHolder, Color.clear);
            _overlay.raycastTarget = false;
            _sealCoverSprite = RuneUiKit.LoadBoxSprite(_sealSkinPath, _sealCoverLayer);
            _overlay.sprite = _sealCoverSprite;
            _overlay.type = _sealCoverSprite != null && _sealCoverSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            var rect = _overlay.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = art;
            rect.anchoredPosition = Vector2.zero;

            _hourglass = UiBuild.AddImage("Hourglass", rect, Color.white);
            _hourglass.raycastTarget = false;
            _hourglass.sprite = RuneUiKit.LoadLayerFile(_hourglassPath, _hourglassFile);
            _hourglass.preserveAspect = true;
            var hourglassRect = _hourglass.rectTransform;
            hourglassRect.anchorMin = hourglassRect.anchorMax = hourglassRect.pivot = new Vector2(0.5f, 0.5f);

            _coolBadgeSprite = RuneUiKit.LoadBoxSprite(_coolBadgeSkinPath, _coolBadgeSkinLayer);
            _sealBadgeSprite = RuneUiKit.LoadBoxSprite(_sealSkinPath, _sealBadgeLayer);
            _badge = UiBuild.AddImage("Badge", rect, _coolBadgeColor);
            _badge.raycastTarget = false;
            _badge.type = Image.Type.Sliced;
            var badgeRect = _badge.rectTransform;
            badgeRect.anchorMin = badgeRect.anchorMax = badgeRect.pivot = new Vector2(0.5f, 0.5f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.layer = gameObject.layer;
            textGo.transform.SetParent(badgeRect, false);
            _badgeText = textGo.AddComponent<Text>();
            _badgeText.font = _label.font;
            _badgeText.fontStyle = FontStyle.Bold;
            _badgeText.fontSize = Mathf.RoundToInt(_badgeFontCss * CssToArt);
            _badgeText.alignment = TextAnchor.MiddleCenter;
            _badgeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _badgeText.verticalOverflow = VerticalWrapMode.Overflow;
            _badgeText.color = Color.white;
            _badgeText.raycastTarget = false;
            var textRect = _badgeText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        }

        private void LayoutOverlay()
        {
            float k = CssToArt;
            float hourglass = _hourglass.gameObject.activeSelf ? _hourglassCss * k : 0f;
            float gap = hourglass > 0f ? _overlayGapCss * k : 0f;
            float badgeHeight = _badgeHeightCss * k;
            float top = (hourglass + gap + badgeHeight) * 0.5f;

            _hourglass.rectTransform.sizeDelta = new Vector2(hourglass, hourglass);
            _hourglass.rectTransform.anchoredPosition = new Vector2(0f, top - hourglass * 0.5f);
            _badge.rectTransform.sizeDelta = new Vector2(_badgeText.preferredWidth + _badgePaddingCss * k, badgeHeight);
            _badge.rectTransform.anchoredPosition = new Vector2(0f, top - hourglass - gap - badgeHeight * 0.5f);
        }

        // 모래시계는 2초마다 40%까지 멈춰 있다가 50%까지 반 바퀴 뒤집힌다(프로토타입 hg 키프레임). 태그 깜빡임도 여기서 돌린다.
        private void TickStatusLook()
        {
            if (_look == StatusLook.Cooling && _hourglass != null && _hourglass.gameObject.activeInHierarchy)
            {
                float t = Mathf.Repeat(_swayClock, _hourglassFlipSeconds) / _hourglassFlipSeconds;
                float flip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.5f, t));
                _hourglass.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -180f * flip);
            }

            if (_look == StatusLook.Ready && _tagPulse != null)
            {
                float wave = 0.5f - 0.5f * Mathf.Cos(Mathf.Repeat(_swayClock, _tagPulseSeconds) / _tagPulseSeconds * Mathf.PI * 2f);
                var color = _tagPulseColor;
                color.a *= wave;
                _tagPulse.effectColor = color;
                float size = _tagPulseCss * (((RectTransform)transform).rect.width / _protoCardWidthCss) * wave;
                _tagPulse.effectDistance = new Vector2(size, size);
            }
        }

        public void Show(EffectCardData card, string status, bool dimmed)
        {
            ResetStatusLook();
            int grade = (int)card.Grade;
            _hasCard = true;
            _label.text = string.Format(_cardFormat, _gradeLabels[grade], card.DisplayName, status);
            SetBackground(dimmed ? _gradeColors[grade] * _dimmedTint : _gradeColors[grade]);
            ShowArt(card, status, dimmed);
        }

        public void ShowEmpty()
        {
            ResetStatusLook();
            _hasCard = false;
            _label.text = _emptyText;
            HideArt();
            SetBackground(_emptyColor);
        }

        // 카드 얼굴을 따로 그리는 쪽이 이 슬롯을 클릭 영역으로만 쓰도록 자기 그림과 글자를 숨긴다.
        public void HideVisuals()
        {
            _visualsHidden = true;
            HideArt();
            SetBackground(Color.clear);
            _label.enabled = false;
        }

        // 상대의 아직 쓰지 않은 액티브처럼 정체를 숨겨야 하는 카드에 쓴다.
        public void ShowHidden(string text)
        {
            ResetStatusLook();
            _hasCard = true;
            _label.text = text;
            SetBackground(_emptyColor);
            ShowHiddenArt(text);
        }

        // 그림이 있는 카드는 글자 상자 대신 카드 얼굴을 띄우고, 상태 글자는 프로토타입처럼 카드 위쪽 태그로 옮긴다.
        private void ShowArt(EffectCardData card, string status, bool dimmed)
        {
            if (_visualsHidden || !RuneUiKit.Exists(EffectCardFace.GetArtPath(card)))
            {
                HideArt();
                return;
            }

            EnsureArtHolder();
            if (_artFace == null)
            {
                _artFace = EffectCardFace.Create(_artHolder, _label.font, EffectCardFace.ArtSize);
            }

            SetHiddenArtActive(false);
            _artFace.gameObject.SetActive(true);
            _artFace.Show(card, _artActiveLabel, _artPassiveLabel, null, EffectCardFace.GetGradeColor(card.Grade),
                _artGradeLetters[(int)card.Grade]);
            _artDimmed = dimmed;
            ApplyArtTint();
            ShowArtChrome(status);
        }

        private void ShowHiddenArt(string text)
        {
            if (_visualsHidden || !RuneUiKit.Exists(_hiddenArtPath))
            {
                HideArt();
                return;
            }

            EnsureArtHolder();
            if (_hiddenArt == null)
            {
                _hiddenArt = RuneUiKit.Build(_hiddenArtPath, _artHolder);
                _hiddenArt.Root.anchorMin = _hiddenArt.Root.anchorMax = _hiddenArt.Root.pivot = new Vector2(0.5f, 0.5f);
                _hiddenArt.Root.anchoredPosition = Vector2.zero;
                float fit = Mathf.Min(EffectCardFace.ArtSize.x / _hiddenArt.Size.x, EffectCardFace.ArtSize.y / _hiddenArt.Size.y);
                _hiddenArt.Root.localScale = new Vector3(fit, fit, 1f);
            }

            if (_artFace != null)
            {
                _artFace.gameObject.SetActive(false);
            }

            SetHiddenArtActive(true);
            ShowArtChrome(text);
        }

        private void ShowArtChrome(string status)
        {
            _artHolder.gameObject.SetActive(true);
            _background.color = Color.clear;
            _label.enabled = false;
            _tagText.text = status;
            _tag.gameObject.SetActive(!_tagsHidden && !string.IsNullOrEmpty(status));
            _artLaidOutFor = Vector2.zero;
            LayoutArt();
        }

        private void HideArt()
        {
            if (_artHolder == null)
            {
                return;
            }

            _artHolder.gameObject.SetActive(false);
            _tag.gameObject.SetActive(false);
            if (!_visualsHidden)
            {
                _label.enabled = true;
            }
        }

        private void SetHiddenArtActive(bool active)
        {
            if (_hiddenArt != null)
            {
                _hiddenArt.Root.gameObject.SetActive(active);
            }
        }

        private void EnsureArtHolder()
        {
            if (_artHolder != null)
            {
                return;
            }

            var go = new GameObject("CardArt", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.SetSiblingIndex(_background.transform.GetSiblingIndex() + 1);
            _artHolder = (RectTransform)go.transform;
            _artHolder.anchorMin = _artHolder.anchorMax = _artHolder.pivot = new Vector2(0.5f, 0.5f);
            _artHolder.sizeDelta = Vector2.zero;

            var tagGo = new GameObject("StatusTag", typeof(RectTransform));
            tagGo.layer = gameObject.layer;
            tagGo.transform.SetParent(transform, false);
            _tag = tagGo.AddComponent<Image>();
            _tag.color = _tagColor;
            _tag.raycastTarget = false;
            var tagRect = _tag.rectTransform;
            tagRect.anchorMin = tagRect.anchorMax = tagRect.pivot = new Vector2(0.5f, 1f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.layer = gameObject.layer;
            textGo.transform.SetParent(tagRect, false);
            _tagText = textGo.AddComponent<Text>();
            _tagText.font = _label.font;
            _tagText.fontStyle = FontStyle.Bold;
            _tagText.alignment = TextAnchor.MiddleCenter;
            _tagText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _tagText.verticalOverflow = VerticalWrapMode.Overflow;
            _tagText.color = _tagTextColor;
            _tagText.raycastTarget = false;
            var textRect = _tagText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        }

        // 슬롯 크기는 레이아웃이 나중에 정하므로, 크기가 바뀔 때마다 카드 그림 배율과 태그 크기를 다시 맞춘다.
        private void LayoutArt()
        {
            if (_artHolder == null || !_artHolder.gameObject.activeSelf)
            {
                return;
            }

            var size = ((RectTransform)transform).rect.size;
            if (size == _artLaidOutFor || size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            _artLaidOutFor = size;
            var art = EffectCardFace.ArtSize;
            float scale = Mathf.Min(size.x / art.x, size.y / art.y);
            _artHolder.localScale = new Vector3(scale, scale, 1f);

            float tagHeight = size.y * _tagHeightFactor;
            _tagText.fontSize = Mathf.Max(1, Mathf.RoundToInt(size.y * _tagFontFactor));
            var tagRect = _tag.rectTransform;
            tagRect.anchoredPosition = new Vector2(0f, tagHeight * 0.5f);
            tagRect.sizeDelta = new Vector2(_tagText.preferredWidth + size.x * _tagPaddingFactor, tagHeight);
        }

        private void ApplyArtTint()
        {
            if (_artFace == null)
            {
                return;
            }

            var tint = _grayed ? _artGrayTint : _artDimmed ? _artDimmedTint : Color.white;
            _artFace.SetTint(tint);
        }

        // 눌러서 쓸 수 있는 카드만 버튼이 반응하게 해서 패시브나 사용한 카드를 눌러도 아무 일이 없음을 보여 준다.
        public void SetInteractable(bool interactable)
        {
            _button.interactable = interactable;
        }

        // 레이아웃 그룹은 자식의 scale을 무시하므로, 선택 강조는 크기만 키워도 다른 슬롯 위치가 밀리지 않는다.
        public void SetSelected(bool selected)
        {
            _selected = selected;
            ApplyVisuals();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            SetHovered(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetHovered(false);
        }

        // 카드가 있는 슬롯만 반응한다. 비어 있는 칸이 커지면 오히려 눌러 볼 수 있는 것처럼 보인다.
        public void SetHovered(bool hovered)
        {
            _hovered = hovered && _hasCard;
            _hoverCanvas.overrideSorting = _hovered;
            _hoverCanvas.sortingOrder = _hoverSortingOrder;
        }

        // 프로토타입의 equip: 고른 카드가 있던 자리에서 손패 슬롯으로 날아와 앉고, 금색 테두리가 잠깐 빛난다.
        public void PlayArrive(Vector3 worldFrom)
        {
            // 새 슬롯이 켜진 직후라 레이아웃이 아직 자리를 안 잡았을 수 있어서 먼저 확정한다.
            if (transform.parent is RectTransform parentRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
            }

            EnsureGroup();
            EnsureGlow();
            _hasApplied = false;
            _arriveOffset = transform.parent.InverseTransformVector(worldFrom - transform.position);
            _arriveTime = 0f;
            _arriving = true;
            ApplyVisuals();
        }

        // 테스트가 시간을 직접 넘길 수 있게 Tick을 연다.
        public void Tick(float dt)
        {
            if (_arriving)
            {
                _arriveTime += dt;
            }

            _swayClock += dt;
            if (_revealAge >= 0f)
            {
                _revealAge += dt;
            }

            LayoutArt();
            TickStatusLook();
            _hoverK = Mathf.MoveTowards(_hoverK, _hovered ? 1f : 0f, dt / _hoverSeconds);
            ApplyVisuals();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        // 날아오기·흔들림·호버·강조를 합쳐 위치와 크기를 한 번에 정한다.
        private void ApplyVisuals()
        {
            float arriveRemain = 0f;
            if (_arriving)
            {
                float moveK = Mathf.Clamp01(_arriveTime / _arriveDuration);
                arriveRemain = 1f - UiEase.CubicBezier(_arriveEase.x, _arriveEase.y, _arriveEase.z, _arriveEase.w, moveK);
                _group.alpha = Mathf.Lerp(1f, _arriveStartAlpha, arriveRemain);

                // 글로우는 처음 60%는 그대로 켜 두고 나머지에서 꺼진다(프로토타입 newF).
                float glowK = Mathf.Clamp01(_arriveTime / _glowDuration);
                float glowAlpha = glowK < _glowHoldUntil ? 1f : 1f - Mathf.InverseLerp(_glowHoldUntil, 1f, glowK);
                var glowColor = _glowColor;
                glowColor.a *= glowAlpha;
                _glow.effectColor = glowColor;

                if (_arriveTime >= Mathf.Max(_arriveDuration, _glowDuration))
                {
                    _arriving = false;
                    arriveRemain = 0f;
                    _glow.effectColor = Color.clear;
                    _group.alpha = _spotlight == SpotlightState.Dimmed ? _spotlightDimAlpha : 1f;
                }
            }

            // 강조 중이거나 날아오는 중에는 흔들리지 않는다(프로토타입: pflash, new 카드 제외).
            bool swaying = _swayEnabled && _hasCard && _spotlight == SpotlightState.Normal && !_arriving;
            float sway = 0f;
            if (swaying)
            {
                float phase = (_swayClock + _index * _swayPhasePerIndex) / _swayPeriod;
                sway = _swayAmplitude * (1f - Mathf.Cos(phase * Mathf.PI * 2f)) * 0.5f;
            }

            float hover = Mathf.SmoothStep(0f, 1f, _hoverK);
            Vector3 offset = _arriveOffset * arriveRemain + Vector3.up * (sway + _hoverLift * hover);

            // 레이아웃이 위치를 다시 잡으면 그 자리를 새 기준으로 삼고, 아니면 지난번 기준에 오프셋만 더한다.
            if (!_hasApplied || (transform.localPosition - _lastAppliedPosition).sqrMagnitude > 0.0001f)
            {
                _restPosition = transform.localPosition;
            }

            transform.localPosition = _restPosition + offset;
            _lastAppliedPosition = transform.localPosition;
            _hasApplied = true;

            float baseScale = _selected ? _selectedScale : _spotlight == SpotlightState.Lit ? _spotlightScale : 1f;
            float scale = baseScale * Mathf.Lerp(1f, _hoverScale, hover) * Mathf.Lerp(1f, _arriveStartScale, arriveRemain);
            // 드러나는 동안은 가로 폭을 0에서 키워 세로축으로 도는 것처럼 보이게 하고, 기울기도 0에서 자기 각도로 돌아온다.
            float reveal = 1f;
            if (_revealAge >= 0f)
            {
                reveal = Mathf.Clamp01(_revealAge / _revealSeconds);
                if (reveal >= 1f)
                {
                    _revealAge = -1f;
                }
            }

            transform.localScale = new Vector3(scale * Mathf.Sin(reveal * Mathf.PI * 0.5f), scale, 1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, -_fanRotation * (1f - hover) * reveal);
        }

        private void EnsureGroup()
        {
            if (_group == null)
            {
                _group = GetComponent<CanvasGroup>();
                if (_group == null)
                {
                    _group = gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        // 카드 그림을 띄운 슬롯은 바탕이 투명이라 바탕 테두리 빛이 보이지 않는다. 그때는 카드 그림의 바탕 겹에 빛을 단다.
        // 카드가 바뀌면 그림이 새로 만들어지므로 날아올 때마다 대상을 다시 고른다.
        private void EnsureGlow()
        {
            Graphic target = null;
            if (_artHolder != null && _artHolder.gameObject.activeSelf && _artFace != null && _artFace.gameObject.activeSelf)
            {
                target = _artFace.FrameGraphic;
            }

            if (target == null)
            {
                target = _background;
            }

            if (_glow != null && _glow.gameObject == target.gameObject)
            {
                return;
            }

            if (_glow != null)
            {
                _glow.effectColor = Color.clear;
            }

            // 같은 바탕 겹에 초록 테두리(Outline)가 붙어 있을 수 있어서 그것은 건너뛴다.
            _glow = null;
            foreach (var outline in target.GetComponents<Outline>())
            {
                if (outline != _readyRing)
                {
                    _glow = outline;
                    break;
                }
            }

            if (_glow == null)
            {
                _glow = target.gameObject.AddComponent<Outline>();
            }

            // 카드 그림은 슬롯보다 작게 줄여 놓았으므로, 그만큼 빛 두께를 키워 화면에서 같은 두께로 보이게 한다.
            float relative = target.transform.lossyScale.x / Mathf.Max(0.0001f, transform.lossyScale.x);
            _glow.effectDistance = _glowDistance / Mathf.Max(0.0001f, relative);
            _glow.effectColor = Color.clear;
        }

        // 패시브 발동 연출: 발동하는 카드만 밝고 크게, 나머지는 흐리게 해서 어느 카드가 점수에 더해지는지 눈에 띄게 한다.
        public void SetSpotlight(SpotlightState state)
        {
            EnsureGroup();

            bool gray = state == SpotlightState.Dimmed;
            if (gray != _grayed)
            {
                if (gray)
                {
                    _labelColor = _label.color;
                }
                else
                {
                    _label.color = _labelColor;
                }

                _grayed = gray;
                SetBackground(_baseBackground);
                ApplyArtTint();
                if (gray)
                {
                    _label.color = Desaturate(_labelColor);
                }
            }

            _spotlight = state;
            _group.alpha = gray ? _spotlightDimAlpha : 1f;
            ApplyVisuals();
        }

        // 배경색을 바꾸는 모든 곳이 이 함수를 지나게 해서, 흐려진 동안에도 새 색이 흑백으로 적용되게 한다.
        private void SetBackground(Color color)
        {
            _baseBackground = color;
            bool artShown = _artHolder != null && _artHolder.gameObject.activeSelf;
            _background.color = artShown ? Color.clear : _grayed ? Desaturate(color) : color;
        }

        private Color Desaturate(Color color)
        {
            float luminance = color.r * 0.299f + color.g * 0.587f + color.b * 0.114f;
            return Color.Lerp(color, new Color(luminance, luminance, luminance, color.a), _spotlightGrayAmount);
        }

        private void HandleClick()
        {
            Clicked?.Invoke(_index);
        }
    }
}
