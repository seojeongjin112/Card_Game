using System;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 프로토타입 renderFan처럼 장착 카드를 부채꼴로 겹쳐 놓는다. 값은 모두 프로토타입(1440 무대) px이고 무대 배율로 늘려 쓴다.
    [Serializable]
    public class UiFanLayout
    {
        [SerializeField] private Vector2 _cardSizeCss = new Vector2(126f, 176f);

        // 카드 묶음 가운데 위쪽 점(프로토타입 #fanMe / #fanOp 위치, 1440x810 무대 기준).
        [SerializeField] private Vector2 _topCenterCss = new Vector2(712f, 614f);

        // 장수에 따라 간격과 기울기를 줄인다. 프로토타입: 내 패 6장 초과 74 · 5장 초과 84 · 그 외 104.
        [SerializeField] private int[] _spacingCountSteps = { 6, 5 };
        [SerializeField] private float[] _spacingCss = { 74f, 84f, 104f };
        [SerializeField] private int _rotationCountStep = 5;
        [SerializeField] private float _rotationManyDeg = 5f;
        [SerializeField] private float _rotationFewDeg = 6f;
        [SerializeField] private float _dropPerStepCss = 9f;

        // transform-origin 50% 120%: 카드 아래쪽 바깥에서 돈다.
        [SerializeField] private float _originFromTop = 1.2f;

        public UiFanLayout()
        {
        }

        public UiFanLayout(Vector2 cardSizeCss, Vector2 topCenterCss, int[] spacingCountSteps, float[] spacingCss,
            float rotationManyDeg, float rotationFewDeg, float dropPerStepCss, float originFromTop)
        {
            _cardSizeCss = cardSizeCss;
            _topCenterCss = topCenterCss;
            _spacingCountSteps = spacingCountSteps;
            _spacingCss = spacingCss;
            _rotationManyDeg = rotationManyDeg;
            _rotationFewDeg = rotationFewDeg;
            _dropPerStepCss = dropPerStepCss;
            _originFromTop = originFromTop;
        }

        public Vector2 CardSize => _cardSizeCss * RuneUiKit.Scale;

        // 슬롯을 부채꼴 자리에 놓고 그 카드의 기울기(도, 시계 방향 +)를 돌려준다.
        public float Place(RectTransform slot, RectTransform container, int index, int count)
        {
            float s = RuneUiKit.Scale;
            float spacing = _spacingCss[_spacingCss.Length - 1];
            for (int i = 0; i < _spacingCountSteps.Length; i++)
            {
                if (count > _spacingCountSteps[i])
                {
                    spacing = _spacingCss[i];
                    break;
                }
            }

            float rotation = count > _rotationCountStep ? _rotationManyDeg : _rotationFewDeg;
            float k = index - (count - 1) * 0.5f;
            var size = CardSize;

            // 무대 가운데 기준 좌표로 바꾼 뒤 컨테이너 기준으로 옮긴다. 컨테이너가 어디에 있든 프로토타입과 같은 자리에 놓인다.
            var stage = (RectTransform)container.parent;
            var topCenter = new Vector2((_topCenterCss.x - RuneUiKit.StageCss.x * 0.5f) * s, (RuneUiKit.StageCss.y * 0.5f - _topCenterCss.y) * s);
            Vector2 local = container.InverseTransformPoint(stage.TransformPoint(topCenter));

            slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
            slot.pivot = new Vector2(0.5f, 1f - _originFromTop);
            slot.sizeDelta = size;
            float top = local.y - Mathf.Abs(k) * _dropPerStepCss * s;
            slot.anchoredPosition = new Vector2(local.x + k * spacing * s - container.rect.center.x, top - size.y * _originFromTop - container.rect.center.y);
            return k * rotation;
        }

        // 부채꼴은 코드가 자리를 정하므로 장면에 붙은 정렬 컴포넌트는 실행 중에만 끈다(장면 파일은 그대로).
        public static void DisableLayoutGroup(Component container)
        {
            var group = container.GetComponent<LayoutGroup>();
            if (group != null)
            {
                group.enabled = false;
            }
        }
    }
}
