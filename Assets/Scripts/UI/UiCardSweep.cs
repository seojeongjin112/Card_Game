using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poker_Card
{
    // 씬 전환 연출: 앞면과 뒷면의 작은 카드들이 날아와 커다란 문양(♠→♥→♦→♣ 순서)을 만들고, 씬이 바뀐 뒤 흩어지며 걷힌다.
    // 두 씬에 걸쳐 이어져야 하므로 씬 밖에 하나만 만들어 남겨 둔다.
    public class UiCardSweep : MonoBehaviour
    {
        private const int SortingOrder = 32000;
        private const int CornerTextureSize = 96;
        private const float CornerRadius = 32f;
        private static readonly string[] Suits = { "♠", "♥", "♦", "♣" };
        private static readonly string[] Ranks = { "A", "K", "Q", "J" };

        [SerializeField] private float _coverSeconds = 0.8f;
        [SerializeField] private float _holdSeconds = 0.35f;
        [SerializeField] private float _revealSeconds = 0.55f;
        [SerializeField] private float _staggerPortion = 0.5f;
        [SerializeField] private float _shadePortion = 0.4f;
        [SerializeField] private float _shapeHalfSize = 470f;
        [SerializeField] private Vector2 _cardSize = new Vector2(46f, 62f);
        [SerializeField] private Vector2 _cardStep = new Vector2(44f, 58f);
        [SerializeField] private float _spinDegrees = 220f;
        [SerializeField] private float _tiltDegrees = 6f;
        [SerializeField] private float _maxStep = 1f / 30f;
        [SerializeField] private float _edge = 2f;
        [SerializeField] private Color _paper = new Color(0.97f, 0.95f, 0.9f, 1f);
        [SerializeField] private Color _gold = new Color(0.85f, 0.66f, 0.2f, 1f);
        [SerializeField] private Color _black = new Color(0.09f, 0.1f, 0.12f, 1f);
        [SerializeField] private Color _red = new Color(0.8f, 0.12f, 0.12f, 1f);
        [SerializeField] private Color _backColor = new Color(0.13f, 0.16f, 0.34f, 1f);
        [SerializeField] private Color _backdrop = new Color(0.008f, 0.045f, 0.035f, 1f);

        private enum Phase { Idle, Covering, Loading, Holding, Revealing }

        private static UiCardSweep _instance;

        private class Card
        {
            public RectTransform Root;
            public Image Face;
            public GameObject Back;
            public Text Center;
            public Text Corner;
            public Vector2 Slot;
            public float Order;
            public float Tilt;
        }

        private GameObject _canvasRoot;
        private RectTransform _canvasRect;
        private Image _shade;
        private Sprite _rounded;
        private Font _font;
        private readonly List<Card> _cards = new List<Card>();
        private int _count;
        private int _nextSuit;
        private Phase _phase;
        private float _clock;
        private string _scene;

        public static bool IsBusy => _instance != null && _instance._phase != Phase.Idle;

        // 이미 전환 중이면 무시한다.
        public static void Go(string sceneName)
        {
            if (_instance == null)
            {
                var go = new GameObject("UiCardSweep");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<UiCardSweep>();
                _instance.Build();
            }

            _instance.Begin(sceneName);
        }

        private void Build()
        {
            _canvasRoot = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvasRoot.transform.SetParent(transform, false);
            var canvas = _canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = _canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UiBuild.StageWidth, UiBuild.StageHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _canvasRect = (RectTransform)_canvasRoot.transform;

            _shade = UiBuild.AddImage("Shade", _canvasRect, Color.clear);
            UiBuild.Stretch(_shade.rectTransform);
            _shade.raycastTarget = true;

            // 그림 파일을 늘리면 픽셀이 보이므로, 카드는 둥근 판(9분할)과 글자 문양으로 그 크기에 맞춰 그린다.
            _rounded = CreateRoundedSprite();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _canvasRoot.SetActive(false);
        }

        // 문양마다 필요한 장수가 달라 모자랄 때만 만들고, 만든 카드는 계속 돌려 쓴다(풀링).
        private Card BuildCard()
        {
            var card = new Card();
            var edge = AddPanel("Card", _canvasRect, _rounded, _gold);
            card.Root = edge.rectTransform;
            card.Root.anchorMin = card.Root.anchorMax = card.Root.pivot = new Vector2(0.5f, 0.5f);
            card.Root.sizeDelta = _cardSize;
            card.Face = AddInset("Face", card.Root, _paper, _edge);

            // 뒷면: 남색 판 안에 금색 테를 한 겹 더 두르고 가운데에 마름모를 놓는다.
            var frame = AddInset("BackFrame", card.Face.rectTransform, _gold, _edge * 2f);
            AddInset("BackInner", frame.rectTransform, _backColor, _edge * 0.6f);
            var gem = AddMark("Gem", frame.rectTransform, _font);
            SetMark(gem, "◆", _cardSize.x * 0.42f, _gold, Vector2.zero);
            card.Back = frame.gameObject;

            card.Center = AddMark("Center", card.Face.rectTransform, _font);
            card.Corner = AddMark("Corner", card.Face.rectTransform, _font);
            return card;
        }

        private Image AddInset(string name, RectTransform parent, Color color, float inset)
        {
            var image = AddPanel(name, parent, _rounded, color);
            UiBuild.Stretch(image.rectTransform);
            image.rectTransform.offsetMin = Vector2.one * inset;
            image.rectTransform.offsetMax = -Vector2.one * inset;
            return image;
        }

        private static Image AddPanel(string name, RectTransform parent, Sprite sprite, Color color)
        {
            var image = UiBuild.AddImage(name, parent, color);
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            // 작은 카드에서도 모서리가 뭉개지지 않게 9분할 테두리를 줄여 그린다.
            image.pixelsPerUnitMultiplier = 4f;
            image.raycastTarget = false;
            return image;
        }

        private static Text AddMark(string name, RectTransform parent, Font font)
        {
            var text = UiBuild.AddText(name, parent, font, 10, Color.black, FontStyle.Bold, TextAnchor.MiddleCenter);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 0.9f;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return text;
        }

        // 가장자리를 한 픽셀 폭으로 부드럽게 칠한 둥근 사각형.
        private static Sprite CreateRoundedSprite()
        {
            var texture = new Texture2D(CornerTextureSize, CornerTextureSize, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            float half = CornerTextureSize / 2f;
            for (int y = 0; y < CornerTextureSize; y++)
            {
                for (int x = 0; x < CornerTextureSize; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - CornerRadius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - CornerRadius), 0f);
                    float alpha = Mathf.Clamp01(CornerRadius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            var border = Vector4.one * (CornerRadius + 1f);
            return Sprite.Create(texture, new Rect(0, 0, CornerTextureSize, CornerTextureSize), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, border);
        }

        private static void SetMark(Text text, string value, float fontSize, Color color, Vector2 position)
        {
            text.text = value;
            text.fontSize = Mathf.RoundToInt(fontSize);
            text.color = color;
            text.rectTransform.anchoredPosition = position;
        }

        // 문양 안에 드는 격자 자리마다 카드를 한 장씩 놓고, 앞면과 뒷면을 번갈아 보여 준다.
        private void Layout(int suit)
        {
            int columns = Mathf.FloorToInt(_shapeHalfSize / _cardStep.x);
            int rows = Mathf.FloorToInt(_shapeHalfSize / _cardStep.y);
            var color = suit == 1 || suit == 2 ? _red : _black;
            _count = 0;
            for (int column = -columns; column <= columns; column++)
            {
                for (int row = -rows; row <= rows; row++)
                {
                    var slot = new Vector2(column * _cardStep.x, row * _cardStep.y);
                    if (!IsInside(suit, slot.x / _shapeHalfSize, slot.y / _shapeHalfSize))
                    {
                        continue;
                    }

                    if (_count == _cards.Count)
                    {
                        _cards.Add(BuildCard());
                    }

                    var card = _cards[_count++];
                    bool front = (column + row) % 2 == 0;
                    card.Slot = slot;
                    card.Tilt = Random.Range(-_tiltDegrees, _tiltDegrees);

                    // 아래에서부터 위로 쌓이듯 도착하게 한다.
                    card.Order = Mathf.Clamp01((row + rows) / (2f * rows) * 0.8f + Random.value * 0.2f);
                    card.Root.gameObject.SetActive(true);
                    card.Back.SetActive(!front);
                    card.Center.enabled = card.Corner.enabled = front;
                    SetMark(card.Center, Suits[suit], _cardSize.x * 0.68f, color, new Vector2(0f, -_cardSize.y * 0.08f));
                    SetMark(card.Corner, Ranks[Mathf.Abs(column * 3 + row) % Ranks.Length], _cardSize.x * 0.24f, color,
                        new Vector2(-_cardSize.x * 0.27f, _cardSize.y * 0.31f));
                }
            }

            for (int i = _count; i < _cards.Count; i++)
            {
                _cards[i].Root.gameObject.SetActive(false);
            }
        }

        // x, y는 문양 가운데를 0으로 한 -1~1 좌표(위가 +). 카드 격자로도 알아보도록 잎과 줄기 사이를 벌려 둔다.
        private static bool IsInside(int suit, float x, float y)
        {
            float side = Mathf.Abs(x);
            bool stem = y < -0.1f && y >= -1f && side < 0.08f + Mathf.Max(0f, -0.55f - y) * 0.8f;
            switch (suit)
            {
                case 0:
                    return stem || InCircle(side, y, 0.46f, -0.1f, 0.46f) || (y >= -0.1f && y <= 1f && side <= (1f - y) * 0.82f);
                case 1:
                    return IsInHeart(x * 1.2f, y * 1.12f + 0.12f);
                case 2:
                    return side / 0.8f + Mathf.Abs(y) <= 1f;
                default:
                    return stem || InCircle(side, y, 0f, 0.55f, 0.42f) || InCircle(side, y, 0.54f, -0.15f, 0.42f)
                        || (side < 0.2f && y > -0.3f && y < 0.3f);
            }
        }

        private static bool IsInHeart(float x, float y)
        {
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y <= 0f;
        }

        private static bool InCircle(float x, float y, float centerX, float centerY, float radius)
        {
            return (x - centerX) * (x - centerX) + (y - centerY) * (y - centerY) <= radius * radius;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Begin(string sceneName)
        {
            if (_phase != Phase.Idle)
            {
                return;
            }

            _scene = sceneName;
            _phase = Phase.Covering;
            _clock = 0f;
            _canvasRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            Layout(_nextSuit);
            _nextSuit = (_nextSuit + 1) % Suits.Length;
            Apply(0f);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_phase == Phase.Loading)
            {
                _phase = Phase.Holding;
                _clock = 0f;
            }
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float dt)
        {
            if (_phase == Phase.Idle || _phase == Phase.Loading)
            {
                return;
            }

            // 씬을 읽느라 한 프레임이 길어져도 걷히는 연출을 건너뛰지 않게 한 걸음을 제한한다.
            _clock += Mathf.Min(dt, _maxStep);
            if (_phase == Phase.Holding)
            {
                if (_clock >= _holdSeconds)
                {
                    _phase = Phase.Revealing;
                    _clock = 0f;
                }

                return;
            }

            bool covering = _phase == Phase.Covering;
            float k = Mathf.Clamp01(_clock / (covering ? _coverSeconds : _revealSeconds));
            Apply(k);
            if (k < 1f)
            {
                return;
            }

            if (covering)
            {
                _phase = Phase.Loading;
                SceneManager.LoadScene(_scene);
            }
            else
            {
                _phase = Phase.Idle;
                _canvasRoot.SetActive(false);
            }
        }

        // 덮을 때는 바깥에서 돌며 들어와 자리를 잡고, 걷힐 때는 가운데에서 바깥으로 흩어진다.
        private void Apply(float k)
        {
            bool covering = _phase == Phase.Covering;
            var area = _canvasRect.rect.size;
            for (int i = 0; i < _count; i++)
            {
                var card = _cards[i];
                float local = Mathf.Clamp01((k - card.Order * _staggerPortion) / (1f - _staggerPortion));
                float away = covering ? Mathf.Pow(1f - local, 3f) : local * local * local;
                var direction = card.Slot.sqrMagnitude > 1f ? card.Slot.normalized : Vector2.up;
                card.Root.anchoredPosition = card.Slot + direction * (area.x * away);
                card.Root.localRotation = Quaternion.Euler(0f, 0f, card.Tilt + _spinDegrees * away);
            }

            // 씬이 바뀌는 순간이 비치지 않도록, 문양 뒤의 바탕이 먼저 화면을 다 덮는다.
            float shade = covering ? Mathf.Clamp01(k / _shadePortion) : 1f - Mathf.Clamp01((k - 0.4f) / 0.6f);
            _shade.color = new Color(_backdrop.r, _backdrop.g, _backdrop.b, shade);
        }
    }
}
