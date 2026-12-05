using System.Collections.Generic;
using System.Linq;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 족보 컷인: 비스듬한 띠 위에 낸 5장과 족보 이름·점수, 오른쪽에 족보 캐릭터와 말풍선이 나온다.
    // 그림은 Resources의 {band|char|bubble}_{족보 번호}를 쓰고, 씬에 오브젝트를 두지 않으려고 코드로 만들어 감독의 Tick이 돌린다.
    public class UiHandCutIn : MonoBehaviour
    {
        private const int CardCount = 5;
        private const float Width = 1920f;
        private const float Height = 1080f;

        [SerializeField] private string _folder = "RuneUI/족보/";
        [SerializeField] private float _duration = 2.4f;
        [SerializeField] private float _exitSeconds = 0.25f;
        [SerializeField] private float _slideSeconds = 0.22f;
        [SerializeField] private float _characterDelay = 0.1f;
        [SerializeField] private float _cardDelay = 0.2f;
        [SerializeField] private float _cardStagger = 0.06f;
        [SerializeField] private float _textDelay = 0.45f;
        [SerializeField] private float _bubbleDelay = 0.65f;
        [SerializeField] private float _dimAlpha = 0.65f;
        [SerializeField] private float _tiltDegrees = 5.5f;

        [Header("1920x1080 기준, 왼쪽 위에서부터의 위치")]
        [SerializeField] private Vector2 _characterCenter = new Vector2(1490f, 540f);
        [SerializeField] private float _characterHeight = 1060f;
        [SerializeField] private Vector2 _firstCardCenter = new Vector2(210f, 540f);
        [SerializeField] private float _cardSpacing = 192f;
        [SerializeField] private Vector2 _cardSize = new Vector2(172f, 236f);
        [SerializeField] private Vector2 _textStart = new Vector2(190f, 800f);
        [SerializeField] private float _textMaxWidth = 1040f;
        [SerializeField] private float _textLineGap = 110f;
        [SerializeField] private float _bubbleScale = 0.7f;
        [SerializeField] private float _bubbleTop = 900f;
        [SerializeField] private float _bubbleMargin = 20f;

        [SerializeField] private string _scoreFormat = "{0}점";
        [SerializeField] private Color _nameColor = new Color(1f, 0.96f, 0.88f, 1f);
        [SerializeField] private Color _goldColor = new Color(1f, 0.8f, 0.28f, 1f);

        private CanvasGroup _group;
        private Image _dim;
        private Image _band;
        private Image _character;
        private Image _bubble;
        private readonly Image[] _cards = new Image[CardCount];
        private RectTransform _textRoot;
        private CanvasGroup _textGroup;
        private Text _name;
        private Text _english;
        private Text _score;
        private int _shownCards;
        private float _clock = -1f;

        public bool IsPlaying => _clock >= 0f;

        public float Duration => _duration;

        public static UiHandCutIn Create(RectTransform parent, Font font)
        {
            var go = new GameObject("HandCutIn", typeof(RectTransform), typeof(CanvasGroup));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            UiBuild.Stretch((RectTransform)go.transform);
            var cutIn = go.AddComponent<UiHandCutIn>();
            cutIn.Build(font);
            go.SetActive(false);
            return cutIn;
        }

        private void Build(Font font)
        {
            var root = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            _dim = AddImage("Dim", root);
            UiBuild.Stretch(_dim.rectTransform);

            var stageGo = new GameObject("Stage", typeof(RectTransform));
            stageGo.layer = gameObject.layer;
            stageGo.transform.SetParent(root, false);
            var stage = (RectTransform)stageGo.transform;
            stage.sizeDelta = new Vector2(Width, Height);

            _band = AddImage("Band", stage);
            for (int i = 0; i < CardCount; i++)
            {
                _cards[i] = AddImage("Card", stage);
                _cards[i].rectTransform.sizeDelta = _cardSize;
                UiBuild.AddShadow(_cards[i], new Color(0f, 0f, 0f, 0.6f), new Vector2(6f, -8f));
            }

            var textGo = new GameObject("Texts", typeof(RectTransform), typeof(CanvasGroup));
            textGo.layer = gameObject.layer;
            textGo.transform.SetParent(stage, false);
            _textRoot = (RectTransform)textGo.transform;
            _textRoot.sizeDelta = Vector2.zero;
            _textRoot.localRotation = Quaternion.Euler(0f, 0f, _tiltDegrees);
            _textGroup = textGo.GetComponent<CanvasGroup>();
            _name = AddText("Name", font, 100, _nameColor);
            _english = AddText("English", font, 44, _goldColor);
            _score = AddText("Score", font, 84, _goldColor);

            _character = AddImage("Character", stage);
            _character.preserveAspect = true;
            _bubble = AddImage("Bubble", stage);
        }

        // 그림이 없는 족보(하이 카드)는 false를 돌려 아무것도 보여 주지 않는다.
        public bool Play(HandRank rank, string handName, string englishName, int score, IReadOnlyList<PokerCardData> cards)
        {
            int index = (int)rank;
            var band = Resources.Load<Sprite>(_folder + "band_" + index);
            var character = Resources.Load<Sprite>(_folder + "char_" + index);
            if (band == null || character == null)
            {
                return false;
            }

            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            _band.sprite = band;
            // 16:9보다 넓은 화면에서도 띠가 양끝까지 닿게 한다.
            _band.rectTransform.sizeDelta = new Vector2(Mathf.Max(Width, ((RectTransform)transform).rect.width), Height);
            _character.sprite = character;
            _character.rectTransform.sizeDelta =
                new Vector2(_characterHeight * character.rect.width / character.rect.height, _characterHeight);

            var bubble = Resources.Load<Sprite>(_folder + "bubble_" + index);
            _bubble.sprite = bubble;
            _bubble.enabled = bubble != null;
            if (bubble != null)
            {
                var size = bubble.rect.size * _bubbleScale;
                _bubble.rectTransform.sizeDelta = size;

                // 말풍선 꼬리가 캐릭터 아래를 가리키게 두되 화면 밖으로 나가지 않게 한다.
                float x = Mathf.Min(_characterCenter.x, Width - size.x / 2f - _bubbleMargin);
                _bubble.rectTransform.anchoredPosition = ToStage(new Vector2(x, _bubbleTop + size.y / 2f));
            }

            ShowCards(cards);
            ShowTexts(handName, englishName, score);

            _clock = 0f;
            Apply();
            return true;
        }

        public void Cancel()
        {
            _clock = -1f;
            gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (_clock < 0f)
            {
                return;
            }

            _clock += dt;
            if (_clock >= _duration)
            {
                Cancel();
                return;
            }

            Apply();
        }

        // 같은 숫자가 많은 묶음을 앞에, 그 안에서는 작은 숫자부터 놓는다(시안의 배열).
        private void ShowCards(IReadOnlyList<PokerCardData> cards)
        {
            var ordered = cards == null ? new List<PokerCardData>()
                : cards.GroupBy(card => card.Rank).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).SelectMany(g => g).ToList();
            _shownCards = Mathf.Min(CardCount, ordered.Count);
            for (int i = 0; i < CardCount; i++)
            {
                _cards[i].gameObject.SetActive(i < _shownCards);
                if (i < _shownCards)
                {
                    _cards[i].sprite = ordered[i].Sprite;
                }
            }
        }

        // 한 줄에 다 못 들어가는 긴 이름은 영어 이름과 점수를 아랫줄로 내린다.
        private void ShowTexts(string handName, string englishName, int score)
        {
            _name.text = handName;
            _english.text = englishName;
            _score.text = string.Format(_scoreFormat, score);

            const float gap = 24f;
            float nameWidth = _name.preferredWidth;
            float englishWidth = _english.preferredWidth;
            bool twoLines = nameWidth + englishWidth + _score.preferredWidth + gap * 2f > _textMaxWidth;
            float x = twoLines ? 0f : nameWidth + gap;
            float y = twoLines ? -_textLineGap : 0f;

            _name.rectTransform.anchoredPosition = Vector2.zero;
            _english.rectTransform.anchoredPosition = new Vector2(x, y - 6f);
            _score.rectTransform.anchoredPosition = new Vector2(x + englishWidth + gap, y);
        }

        private void Apply()
        {
            _group.alpha = 1f - Mathf.Clamp01((_clock - (_duration - _exitSeconds)) / _exitSeconds);
            _dim.color = new Color(0f, 0f, 0f, _dimAlpha * Ease(0f));

            _band.rectTransform.anchoredPosition = new Vector2(-_band.rectTransform.sizeDelta.x * (1f - Ease(0f)), 0f);
            _character.rectTransform.anchoredPosition = ToStage(_characterCenter) + Vector2.right * (900f * (1f - Ease(_characterDelay)));

            float slope = Mathf.Tan(_tiltDegrees * Mathf.Deg2Rad);
            for (int i = 0; i < _shownCards; i++)
            {
                float k = Ease(_cardDelay + i * _cardStagger);
                var position = _firstCardCenter + new Vector2(i * _cardSpacing, -i * _cardSpacing * slope);
                var rect = _cards[i].rectTransform;
                rect.anchoredPosition = ToStage(position) + Vector2.up * (60f * (1f - k));
                rect.localRotation = Quaternion.Euler(0f, 0f, _tiltDegrees);
                _cards[i].color = new Color(1f, 1f, 1f, k);
            }

            float text = Ease(_textDelay);
            _textGroup.alpha = text;
            _textRoot.anchoredPosition = ToStage(_textStart) + Vector2.left * (120f * (1f - text));

            // 말풍선은 살짝 크게 튀었다가 제 크기로 돌아온다.
            float b = Mathf.Clamp01((_clock - _bubbleDelay) / _slideSeconds);
            float pop = b + Mathf.Sin(b * Mathf.PI) * 0.18f;
            _bubble.rectTransform.localScale = Vector3.one * pop;
        }

        private float Ease(float delay)
        {
            float k = Mathf.Clamp01((_clock - delay) / _slideSeconds);
            return 1f - (1f - k) * (1f - k) * (1f - k);
        }

        private static Vector2 ToStage(Vector2 fromTopLeft)
        {
            return new Vector2(fromTopLeft.x - Width / 2f, Height / 2f - fromTopLeft.y);
        }

        private Image AddImage(string name, RectTransform parent)
        {
            var image = UiBuild.AddImage(name, parent, Color.white);
            image.gameObject.layer = gameObject.layer;
            image.raycastTarget = false;
            return image;
        }

        private Text AddText(string name, Font font, int size, Color color)
        {
            var text = UiBuild.AddText(name, _textRoot, font, size, color, FontStyle.Bold, TextAnchor.MiddleLeft);
            text.gameObject.layer = gameObject.layer;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(0f, size * 1.3f);
            UiBuild.AddShadow(text, new Color(0f, 0f, 0f, 0.8f), new Vector2(5f, -5f));
            return text;
        }
    }
}
