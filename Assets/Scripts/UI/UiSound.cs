using Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poker_Card
{
    // 버튼·카드 하나에 붙는 소리. 마우스를 올리면 마우스오버 소리, 누르면 클릭 소리를 낸다.
    // 누를 수 없는(비활성) 상태에서는 조용하다. UiSoundAttacher가 화면의 버튼마다 자동으로 붙인다.
    public class UiSound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
    {
        private Selectable _selectable;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (IsUsable())
            {
                GameAudio.Play(SoundId.UiHover);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsUsable())
            {
                GameAudio.Play(SoundId.UiClick);
            }
        }

        private bool IsUsable()
        {
            return _selectable != null && _selectable.IsInteractable() && _selectable.isActiveAndEnabled;
        }
    }
}
