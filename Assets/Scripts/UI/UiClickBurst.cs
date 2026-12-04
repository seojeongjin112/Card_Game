using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Poker_Card
{
    // 클릭한 자리의 금색 링과 문양 조각. 버튼은 UiClickFx가 부르고, 빈 화면 클릭은 여기서 직접 알아챈다.
    // 버튼이 눌리자마자 사라지거나 씬이 바뀌어도 이어지도록 씬 밖의 전용 캔버스에 그린다.
    // 클릭마다 만들고 부수지 않게 묶음을 미리 만들어 돌려 쓴다(풀링).
    public class UiClickBurst : MonoBehaviour
    {
        private const int PoolSize = 4;
        private const int ShardCount = 8;
        private const int RingTextureSize = 128;
        private const int SortingOrder = 31000;
        private static readonly string[] Suits = { "♠", "♥", "♦", "♣" };

        [SerializeField] private float _seconds = 0.45f;
        [SerializeField] private float _ringStartSize = 30f;
        [SerializeField] private float _ringEndSize = 170f;
        [SerializeField] private float _shardDistance = 100f;
        [SerializeField] private float _shardFall = 36f;
        [SerializeField] private int _shardFontSize = 30;
        [SerializeField] private Color _gold = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private Color _red = new Color(1f, 0.42f, 0.32f, 1f);

        private static UiClickBurst _instance;

        private readonly Burst[] _pool = new Burst[PoolSize];
        private int _next;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();

        private class Burst
        {
            public RectTransform Root;
            public Image Ring;
            public readonly Text[] Shards = new Text[ShardCount];
            public float Clock = -1f;
            public float Angle;
        }

        public static void Play(Vector2 screenPosition)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Ensure();
            _instance.Show(screenPosition);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Ensure()
        {
            if (_instance != null)
            {
                return;
            }

            var go = new GameObject("UiClickBurst", typeof(Canvas));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            _instance = go.AddComponent<UiClickBurst>();
            _instance.Build();
        }

        // 눌렀을 때 반응할 것이 아무것도 없는 자리인지 본다. 버튼·카드 위라면 그쪽 반응에 맡긴다.
        public bool IsEmptySpot(Vector2 screenPosition)
        {
            var events = EventSystem.current;
            if (events == null)
            {
                return true;
            }

            _hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screenPosition }, _hits);
            return _hits.Count == 0 || ExecuteEvents.GetEventHandler<IPointerClickHandler>(_hits[0].gameObject) == null;
        }

        private void Build()
        {
            var ringSprite = CreateRingSprite();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < PoolSize; i++)
            {
                var burst = new Burst();
                burst.Root = AddRect("Burst", (RectTransform)transform);
                burst.Ring = AddRect("Ring", burst.Root).gameObject.AddComponent<Image>();
                burst.Ring.sprite = ringSprite;
                burst.Ring.raycastTarget = false;
                for (int s = 0; s < ShardCount; s++)
                {
                    var text = AddRect("Shard", burst.Root).gameObject.AddComponent<Text>();
                    text.font = font;
                    text.fontSize = _shardFontSize;
                    text.alignment = TextAnchor.MiddleCenter;
                    text.text = Suits[s % Suits.Length];
                    text.raycastTarget = false;
                    text.rectTransform.sizeDelta = Vector2.one * (_shardFontSize * 1.6f);
                    burst.Shards[s] = text;
                }

                burst.Root.gameObject.SetActive(false);
                _pool[i] = burst;
            }
        }

        private void Show(Vector2 screenPosition)
        {
            var burst = _pool[_next];
            _next = (_next + 1) % PoolSize;
            burst.Clock = 0f;
            burst.Angle = Random.value * Mathf.PI * 2f;
            burst.Root.position = screenPosition;

            // 화면 크기가 달라도 같은 비율로 보이도록 1080p 기준으로 맞춘다.
            burst.Root.localScale = Vector3.one * (Screen.height / UiBuild.StageHeight);
            burst.Root.gameObject.SetActive(true);
            Apply(burst);
        }

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame && !UiCardSweep.IsBusy)
            {
                var position = pointer.position.ReadValue();
                if (IsEmptySpot(position))
                {
                    Show(position);
                }
            }

            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float dt)
        {
            foreach (var burst in _pool)
            {
                if (burst.Clock < 0f)
                {
                    continue;
                }

                burst.Clock += dt;
                if (burst.Clock >= _seconds)
                {
                    burst.Clock = -1f;
                    burst.Root.gameObject.SetActive(false);
                    continue;
                }

                Apply(burst);
            }
        }

        private void Apply(Burst burst)
        {
            float k = burst.Clock / _seconds;
            float eased = 1f - (1f - k) * (1f - k);
            float alpha = 1f - k * k;
            burst.Ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(_ringStartSize, _ringEndSize, eased);
            burst.Ring.color = new Color(_gold.r, _gold.g, _gold.b, 1f - k);
            for (int s = 0; s < ShardCount; s++)
            {
                float angle = burst.Angle + s * Mathf.PI * 2f / ShardCount;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_shardDistance * eased);
                offset.y -= _shardFall * k * k;
                var shard = burst.Shards[s];
                shard.rectTransform.anchoredPosition = offset;
                shard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (s % 2 == 0 ? 180f : -180f) * eased);
                var color = s % 2 == 0 ? _gold : _red;
                shard.color = new Color(color.r, color.g, color.b, alpha);
            }
        }

        private static RectTransform AddRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Sprite CreateRingSprite()
        {
            var texture = new Texture2D(RingTextureSize, RingTextureSize, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            float center = (RingTextureSize - 1) / 2f;
            for (int y = 0; y < RingTextureSize; y++)
            {
                for (int x = 0; x < RingTextureSize; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    float alpha = Mathf.Clamp01(1f - Mathf.Abs(distance - 0.88f) / 0.1f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, RingTextureSize, RingTextureSize), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
