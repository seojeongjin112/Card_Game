using UnityEngine;
using UnityEngine.EventSystems;

namespace Poker_Card
{
    // 홈 화면 장식 카드를 누르면 한 바퀴 빙글 돌며 파편이 튄다(프로토타입 .fpc 클릭: 0.5초, cubic-bezier(.2,1.2,.4,1)).
    // 기울기 효과와 회전이 겹치지 않도록 이 컴포넌트는 카드 그림(가장 안쪽)만 돌린다.
    public class UiCardSpin : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private float _spinSeconds = 0.5f;
        [SerializeField] private Vector4 _spinEase = new Vector4(0.2f, 1.2f, 0.4f, 1f);
        [SerializeField] private Color[] _burstColors =
        {
            Color.white,
            new Color(1f, 0.353f, 0.235f, 1f),
            new Color(0.902f, 0.639f, 0.235f, 1f)
        };
        [SerializeField] private int _burstCount = 14;
        [SerializeField] private float _burstSpeed = 120f;

        private UiFxSpawner _spawner;
        private Transform _spinTarget;
        private float _time = -1f;

        // 누르는 판정은 바깥 카드가 받고, 도는 것은 안쪽 그림(spinTarget)이다.
        public void Initialize(UiFxSpawner spawner, Transform spinTarget)
        {
            _spawner = spawner;
            _spinTarget = spinTarget;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _time = 0f;
            if (_spawner != null)
            {
                Vector2 center = _spawner.ToLocal((RectTransform)transform);
                _spawner.Burst(center, _burstColors, _burstCount, _burstSpeed);
            }
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float dt)
        {
            if (_time < 0f)
            {
                return;
            }

            _time += dt;
            float k = Mathf.Clamp01(_time / _spinSeconds);
            float eased = UiEase.CubicBezier(_spinEase.x, _spinEase.y, _spinEase.z, _spinEase.w, k);
            if (_spinTarget == null)
            {
                _time = -1f;
                return;
            }

            _spinTarget.localRotation = Quaternion.Euler(0f, eased * 360f, 0f);
            if (k >= 1f)
            {
                _spinTarget.localRotation = Quaternion.identity;
                _time = -1f;
            }
        }
    }
}
