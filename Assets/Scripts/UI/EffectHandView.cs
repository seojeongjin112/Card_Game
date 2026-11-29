using Effect_Card;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 내가 장착한 효과 카드 행. 액티브를 누르면 사용하고, 조정자가 알려 줄 때만 다시 그린다.
    public class EffectHandView : MonoBehaviour
    {
        [SerializeField] private EffectCardSlotView[] _slots;
        [SerializeField] private Text _titleText;
        [SerializeField] private string _titleFormat = "효과 카드 (장착) {0} / {1}";
        [SerializeField] private string _passiveTagText = "패시브 · 자동";
        [SerializeField] private string _readyTagText = "사용 가능";
        [SerializeField] private string _activeUsedNowText = "이번 턴 사용";

        [Header("호버·흔들림 (프로토타입 값을 1920x1080으로 환산)")]
        [SerializeField] private float _hoverLift = 77f;
        [SerializeField] private float _hoverScale = 1.28f;

        [Header("부채꼴 배치 (프로토타입 renderFan, 1440 기준 px)")]
        [SerializeField] private UiFanLayout _fan = new UiFanLayout();

        private EffectBattleCoordinator _coordinator;
        private Font _font;

        private void Awake()
        {
            var label = GetComponentInChildren<Text>(true);
            _font = label != null ? label.font : null;
            UiFanLayout.DisableLayoutGroup(this);
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Initialize(i);
                _slots[i].ConfigureMotion(true, _hoverLift, _hoverScale);
            }
        }

        private void OnEnable()
        {
            foreach (var slot in _slots)
            {
                slot.Clicked += OnSlotClicked;
            }

            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            foreach (var slot in _slots)
            {
                slot.Clicked -= OnSlotClicked;
            }

            Unsubscribe();
        }

        // 장착 중인 카드의 슬롯 뷰. 날아와 앉는 연출처럼 슬롯 자체를 움직여야 할 때 쓴다. 없으면 null이다.
        public EffectCardSlotView GetSlotView(EffectCardData card)
        {
            if (_coordinator == null)
            {
                return null;
            }

            var equipped = _coordinator.Player.Inventory.Equipped;
            for (int i = 0; i < equipped.Count && i < _slots.Length; i++)
            {
                if (equipped[i] == card)
                {
                    return _slots[i];
                }
            }

            return null;
        }

        // lit이 null이면 모두 원래대로, 아니면 그 카드만 밝히고 나머지는 흐리게 한다.
        public void SetSpotlight(EffectCardData lit)
        {
            if (_coordinator == null)
            {
                return;
            }

            var equipped = _coordinator.Player.Inventory.Equipped;
            for (int i = 0; i < _slots.Length; i++)
            {
                bool hasCard = i < equipped.Count;
                var state = lit == null || !hasCard ? EffectCardSlotView.SpotlightState.Normal
                    : equipped[i] == lit ? EffectCardSlotView.SpotlightState.Lit : EffectCardSlotView.SpotlightState.Dimmed;
                _slots[i].SetSpotlight(state);
            }
        }

        // 연출이 카드가 있는 자리에서 터지도록, 장착 중인 카드의 슬롯 위치를 알려 준다. 없으면 null이다.
        public RectTransform GetSlotRect(EffectCardData card)
        {
            if (_coordinator == null)
            {
                return null;
            }

            var equipped = _coordinator.Player.Inventory.Equipped;
            for (int i = 0; i < equipped.Count && i < _slots.Length; i++)
            {
                if (equipped[i] == card)
                {
                    return (RectTransform)_slots[i].transform;
                }
            }

            return null;
        }

        // BattleController가 조정자를 만든 뒤에 한 번 연결해 준다. 효과를 끄면 호출되지 않는다.
        public void Bind(EffectBattleCoordinator coordinator)
        {
            Unsubscribe();
            _coordinator = coordinator;
            if (isActiveAndEnabled)
            {
                Subscribe();
            }

            Refresh();
        }

        // Bind와 OnEnable 중 무엇이 먼저 불려도 한 번만 구독되도록 먼저 해제하고 구독한다.
        private void Subscribe()
        {
            if (_coordinator != null)
            {
                _coordinator.Changed -= Refresh;
                _coordinator.Changed += Refresh;
            }
        }

        private void Unsubscribe()
        {
            if (_coordinator != null)
            {
                _coordinator.Changed -= Refresh;
            }
        }

        // 프로토타입처럼 카드를 누르면 바로 쓰지 않고 "카드 상세" 창을 띄운다. 쓸 수 있는 액티브는 창의 사용 버튼으로 쓴다.
        private void OnSlotClicked(int index)
        {
            var equipped = _coordinator?.Player.Inventory.Equipped;
            if (equipped == null || index >= equipped.Count)
            {
                return;
            }

            var card = equipped[index];
            var tracker = _coordinator.Player.Tracker;
            int cooldown = tracker.GetCooldown(card);
            bool canUse = tracker.CanUse(card) && IsRoundOpen();
            var state = !card.IsActive ? UiCardDetailWindow.UseState.None
                : cooldown > 0 ? UiCardDetailWindow.UseState.Cooling
                : canUse ? UiCardDetailWindow.UseState.Ready
                : tracker.WasUsedThisRound(card) ? UiCardDetailWindow.UseState.UsedNow
                : UiCardDetailWindow.UseState.Idle;

            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            UiCardDetailWindow.Show((RectTransform)canvas.transform, _font, card, state, cooldown,
                () => _coordinator.TryUseActive(true, card));
        }

        private void Refresh()
        {
            if (_coordinator == null)
            {
                return;
            }

            var side = _coordinator.Player;
            var equipped = side.Inventory.Equipped;
            int slotCount = side.Inventory.SlotCount;

            if (_titleText != null)
            {
                _titleText.text = string.Format(_titleFormat, equipped.Count, slotCount);
            }

            // 프로토타입처럼 장착한 카드만 부채꼴로 겹쳐 놓는다. 빈 칸은 보이지 않고 장착 수는 제목이 알려 준다.
            var container = (RectTransform)transform;
            for (int i = 0; i < _slots.Length; i++)
            {
                bool hasCard = i < equipped.Count;
                _slots[i].gameObject.SetActive(hasCard);
                if (!hasCard)
                {
                    continue;
                }

                _slots[i].SetFanRotation(_fan.Place((RectTransform)_slots[i].transform, container, i, equipped.Count));

                ShowCard(_slots[i], equipped[i], side);
            }
        }

        private void ShowCard(EffectCardSlotView slot, EffectCardData card, EffectSideContext side)
        {
            if (!card.IsActive)
            {
                // 폭풍으로 봉인되면 태그 대신 보라 덮개와 "봉인" 배지가 뜬다.
                bool sealedByStorm = side.State.ArePassivesSealed;
                slot.Show(card, sealedByStorm ? string.Empty : _passiveTagText, false);
                slot.SetStatusLook(sealedByStorm ? EffectCardSlotView.StatusLook.Sealed : EffectCardSlotView.StatusLook.Passive, 0);
                slot.SetInteractable(true);
                return;
            }

            // 프로토타입 cardState 순서: 쿨타임 → 이번 턴 사용 → 사용 가능. 쿨타임 중이면 태그 없이 모래시계와 남은 턴만 보인다.
            int cooldown = side.Tracker.GetCooldown(card);
            bool canUse = side.Tracker.CanUse(card) && IsRoundOpen();
            bool usedNow = side.Tracker.WasUsedThisRound(card);
            var look = cooldown > 0 ? EffectCardSlotView.StatusLook.Cooling
                : !canUse ? EffectCardSlotView.StatusLook.None
                : usedNow ? EffectCardSlotView.StatusLook.UsedNow
                : EffectCardSlotView.StatusLook.Ready;
            string status = look == EffectCardSlotView.StatusLook.Ready ? _readyTagText
                : look == EffectCardSlotView.StatusLook.UsedNow ? _activeUsedNowText : string.Empty;

            slot.Show(card, status, cooldown > 0);
            slot.SetStatusLook(look, cooldown);
            slot.SetInteractable(true);
        }

        // 정산 뒤에는 조정자가 사용을 막으므로, 화면도 같은 기준으로 어둡게 보여 준다.
        private bool IsRoundOpen()
        {
            return _coordinator.IsRoundOpen;
        }
    }
}
