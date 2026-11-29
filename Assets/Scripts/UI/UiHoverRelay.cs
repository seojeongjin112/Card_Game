using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Poker_Card
{
    // 코드로 만든 UI에서 마우스가 올라왔는지만 알려 준다. 호버 연출을 따로 돌리는 쪽이 구독한다.
    public class UiHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public event Action<bool> Changed;

        public void OnPointerEnter(PointerEventData eventData)
        {
            Changed?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Changed?.Invoke(false);
        }
    }
}
