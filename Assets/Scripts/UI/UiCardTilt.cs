using UnityEngine;
using UnityEngine.EventSystems;

namespace Poker_Card
{
    // 마우스를 따라 카드가 입체적으로 기울어지는 효과. 레이아웃 그룹은 회전을 무시하므로 위치가 밀리지 않는다.
    // 붙일 때의 회전·위치를 쉬는 자세로 기억해서, 원래 비스듬히 놓인 카드도 기울기가 끝나면 그 자세로 돌아간다.
    public class UiCardTilt : MonoBehaviour, IPointerMoveHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform _target;

        // 포커 카드는 20°, 효과 카드는 14°까지 기운다(프로토타입 값).
        [SerializeField] private float _maxDegrees = 20f;

        // 중심에서 가장자리 사이를 얼마나 빨리 최대 각도에 닿게 할지의 배율. 2면 가장자리 절반 지점에서 최대가 된다.
        [SerializeField] private float _edgeSensitivity = 2f;

        // 마우스를 올리면 살짝 떠오르며 도는 정도(프로토타입 .mc:hover는 위로 6px, -2deg). 0이면 기울기만 한다.
        [SerializeField] private float _hoverLift;
        [SerializeField] private float _hoverRollDegrees;

        private Quaternion _restRotation = Quaternion.identity;
        private Vector2 _restPosition;
        private bool _hovered;

        private void Awake()
        {
            if (_target == null)
            {
                _target = (RectTransform)transform;
            }

            CaptureRest();
        }

        // 코드로 카드를 만들고 자리를 잡은 뒤 붙이는 쪽이 떠오르기 값을 정한다.
        public void Configure(float maxDegrees, float hoverLift, float hoverRollDegrees)
        {
            _maxDegrees = maxDegrees;
            _hoverLift = hoverLift;
            _hoverRollDegrees = hoverRollDegrees;
        }

        // 카드 자리가 바뀐 뒤(배치를 다시 잡은 경우 등) 새 자리를 쉬는 자세로 삼는다.
        public void CaptureRest()
        {
            _restRotation = _target.localRotation;
            _restPosition = _target.anchoredPosition;
        }

        // 들어올 때의 자세가 곧 쉬는 자세다(나갈 때 항상 그 자세로 되돌리므로). 붙인 뒤에 자리를 잡는 화면도 어긋나지 않는다.
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_hovered)
            {
                CaptureRest();
            }

            _hovered = true;
            if (_hoverLift != 0f)
            {
                _target.anchoredPosition = _restPosition + Vector2.up * _hoverLift;
            }
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_target, eventData.position, eventData.pressEventCamera, out Vector2 local);
            Vector2 pivotOffset = (_target.pivot - new Vector2(0.5f, 0.5f)) * _target.rect.size;
            ApplyTilt(new Vector2((local.x + pivotOffset.x) / _target.rect.width, (local.y + pivotOffset.y) / _target.rect.height));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _target.localRotation = _restRotation;
            if (_hoverLift != 0f)
            {
                _target.anchoredPosition = _restPosition;
            }
        }

        // 카드 중심 기준 -0.5~0.5 위치를 받아, 가리키는 쪽이 아래로 눌린 듯 기울인다. 시험에서 직접 부를 수 있게 공개한다.
        public void ApplyTilt(Vector2 normalized)
        {
            float magnitude = Mathf.Min(1f, normalized.magnitude * _edgeSensitivity) * _maxDegrees;
            var tilt = Quaternion.AngleAxis(magnitude, new Vector3(normalized.y, -normalized.x, 0f));
            var roll = Quaternion.Euler(0f, 0f, _hovered ? _hoverRollDegrees : 0f);
            _target.localRotation = tilt * _restRotation * roll;
        }
    }
}
