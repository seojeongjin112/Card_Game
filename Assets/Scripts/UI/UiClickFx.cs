using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poker_Card
{
    // 모든 버튼에 붙는 카드 게임풍 반응: 올리면 살짝 커지고, 누르면 눌렸다가 튕기며, 누른 자리에서 링과 문양이 터진다.
    // 다른 연출도 크기를 바꾸므로 크기를 덮어쓰지 않고, 지난번에 곱한 배율만 걷어 내고 새 배율을 곱한다.
    [RequireComponent(typeof(Selectable))]
    public class UiClickFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [SerializeField] private float _hoverScale = 1.05f;
        [SerializeField] private float _pressScale = 0.92f;
        [SerializeField] private float _followSpeed = 18f;
        [SerializeField] private float _bounceScale = 0.08f;
        [SerializeField] private float _bounceSeconds = 0.25f;
        [SerializeField] private Vector2 _maxScalingSize = new Vector2(620f, 200f);

        private Selectable _selectable;
        private bool _canScale;
        private bool _hovered;
        private bool _pressed;
        private float _level = 1f;
        private float _bounceClock = -1f;
        private Vector3 _baseScale;
        private Vector3 _lastApplied;
        private bool _applied;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();

            // 큰 판이나 카드처럼 자기만의 확대 연출이 있는 것은 크기를 건드리지 않는다.
            var size = ((RectTransform)transform).rect.size;
            _canScale = size.x <= _maxScalingSize.x && size.y <= _maxScalingSize.y
                && GetComponent<PokerCardSlot>() == null && GetComponent<EffectCardSlotView>() == null
                && GetComponent<UiCardTilt>() == null && GetComponent<UiAceCard>() == null;

            // 이미 빛 띠를 가진 버튼(전투의 주요 버튼)은 그대로 둔다.
            if (_canScale && _selectable is Button && GetComponent<UiButtonFx>() == null)
            {
                gameObject.AddComponent<UiButtonFx>().UseShineOnly();
            }
        }

        private void OnDisable()
        {
            if (_applied)
            {
                transform.localScale = _baseScale;
                _applied = false;
            }

            _hovered = false;
            _pressed = false;
            _level = 1f;
            _bounceClock = -1f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_selectable.IsInteractable())
            {
                return;
            }

            _bounceClock = 0f;
            UiClickBurst.Play(eventData.position);
        }

        private void LateUpdate()
        {
            Tick(Time.unscaledDeltaTime);
        }

        // 테스트가 시간을 직접 넘길 수 있게 Tick을 연다.
        public void Tick(float dt)
        {
            if (!_canScale)
            {
                return;
            }

            float target = 1f;
            if (_selectable.IsInteractable())
            {
                target = _pressed ? _pressScale : _hovered ? _hoverScale : 1f;
            }

            _level = Mathf.Lerp(_level, target, 1f - Mathf.Exp(-_followSpeed * dt));
            if (Mathf.Abs(_level - target) < 0.001f)
            {
                _level = target;
            }

            float factor = _level;
            if (_bounceClock >= 0f)
            {
                _bounceClock += dt;
                float k = _bounceClock / _bounceSeconds;
                if (k >= 1f)
                {
                    _bounceClock = -1f;
                }
                else
                {
                    factor *= 1f + _bounceScale * Mathf.Sin(k * Mathf.PI);
                }
            }

            if (!_applied && factor == 1f)
            {
                return;
            }

            if (!_applied || (transform.localScale - _lastApplied).sqrMagnitude > 0.000001f)
            {
                _baseScale = transform.localScale;
            }

            transform.localScale = _baseScale * factor;
            _lastApplied = transform.localScale;
            _applied = factor != 1f;
        }
    }
}
