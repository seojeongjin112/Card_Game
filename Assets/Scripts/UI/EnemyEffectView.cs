using Effect_Card;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 상대가 장착한 효과 카드 행. 패시브는 공개하고, 액티브는 한 번 쓰기 전까지 숨긴다.
    public class EnemyEffectView : MonoBehaviour
    {
        [SerializeField] private EffectCardSlotView[] _slots;
        [SerializeField] private string _hiddenActiveText = "액티브 (비공개)";

        [Header("호버 (프로토타입 값을 1920x1080으로 환산)")]
        [SerializeField] private float _hoverLift = 13f;
        [SerializeField] private float _hoverScale = 1.15f;

        // 프로토타입 .fan.op: 70x96 카드, 6장 이상 28 · 그 외 34 간격, 7도씩 기울고 4px씩 내려간다(origin 50% 140%).
        [Header("부채꼴 배치 (프로토타입 renderFan 상대 쪽, 1440 기준 px)")]
        [SerializeField] private UiFanLayout _fan = new UiFanLayout(new Vector2(70f, 96f), new Vector2(1295f, 230.4f),
            new[] { 5 }, new[] { 28f, 34f }, 7f, 7f, 4f, 1.4f);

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
                _slots[i].ConfigureMotion(false, _hoverLift, _hoverScale);
                _slots[i].SetTagsVisible(false);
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

        // lit이 null이면 모두 원래대로, 아니면 그 카드만 밝히고 나머지는 흐리게 한다.
        public void SetSpotlight(EffectCardData lit)
        {
            if (_coordinator == null)
            {
                return;
            }

            var equipped = _coordinator.Enemy.Inventory.Equipped;
            for (int i = 0; i < _slots.Length; i++)
            {
                bool hasCard = i < equipped.Count;
                var state = lit == null || !hasCard ? EffectCardSlotView.SpotlightState.Normal
                    : equipped[i] == lit ? EffectCardSlotView.SpotlightState.Lit : EffectCardSlotView.SpotlightState.Dimmed;
                _slots[i].SetSpotlight(state);
            }
        }

        // 상대가 액티브를 썼을 때 그 카드 자리에서 연출이 터지도록 슬롯 위치를 알려 준다. 없으면 null이다.
        // 상대 카드는 정보만 보여 준다(사용 줄 없음). 뒷면 카드는 누를 수 없게 막아 두었다.
        private void OnSlotClicked(int index)
        {
            var side = _coordinator?.Enemy;
            if (side == null || index >= side.Inventory.Equipped.Count)
            {
                return;
            }

            var card = side.Inventory.Equipped[index];
            if (card.IsActive && !side.RevealedActives.Contains(card))
            {
                return;
            }

            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            UiCardDetailWindow.Show((RectTransform)canvas.transform, _font, card, UiCardDetailWindow.UseState.None, 0, null);
        }

        // 상대가 쓴 카드를 세워 드러내는 연출처럼 슬롯 자체를 움직여야 할 때 쓴다. 없으면 null이다.
        public EffectCardSlotView GetSlotView(EffectCardData card)
        {
            var rect = GetSlotRect(card);
            return rect != null ? rect.GetComponent<EffectCardSlotView>() : null;
        }

        public RectTransform GetSlotRect(EffectCardData card)
        {
            if (_coordinator == null)
            {
                return null;
            }

            var equipped = _coordinator.Enemy.Inventory.Equipped;
            for (int i = 0; i < equipped.Count && i < _slots.Length; i++)
            {
                if (equipped[i] == card)
                {
                    return (RectTransform)_slots[i].transform;
                }
            }

            return null;
        }

        // BattleController가 조정자를 만든 뒤에 한 번 연결해 준다.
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

        private void Refresh()
        {
            if (_coordinator == null)
            {
                return;
            }

            var side = _coordinator.Enemy;
            var equipped = side.Inventory.Equipped;
            var container = (RectTransform)transform;
            for (int i = 0; i < _slots.Length; i++)
            {
                bool hasCard = i < equipped.Count;
                _slots[i].gameObject.SetActive(hasCard);
                if (!hasCard)
                {
                    continue;
                }

                // 공개된 상대 카드는 눌러서 상세를 볼 수 있다. 비공개 액티브(뒷면)는 누를 수 없다.
                _slots[i].SetInteractable(!equipped[i].IsActive || side.RevealedActives.Contains(equipped[i]));
                _slots[i].SetFanRotation(_fan.Place((RectTransform)_slots[i].transform, container, i, equipped.Count));

                ShowCard(_slots[i], equipped[i], side);
            }
        }

        private void ShowCard(EffectCardSlotView slot, EffectCardData card, EffectSideContext side)
        {
            if (!card.IsActive)
            {
                // 프로토타입은 상대 카드에 태그를 달지 않는다. 봉인만 덮개로 보인다.
                bool sealedByStorm = side.State.ArePassivesSealed;
                slot.Show(card, string.Empty, false);
                slot.SetStatusLook(sealedByStorm ? EffectCardSlotView.StatusLook.Sealed : EffectCardSlotView.StatusLook.None, 0);
                return;
            }

            if (!side.RevealedActives.Contains(card))
            {
                slot.ShowHidden(_hiddenActiveText);
                return;
            }

            // 드러난 상대 액티브도 쿨타임이 남았으면 배지로 보여 줘서 언제 다시 쓸 수 있는지 읽을 수 있게 한다.
            int cooldown = side.Tracker.GetCooldown(card);
            slot.Show(card, string.Empty, cooldown > 0);
            slot.SetStatusLook(cooldown > 0 ? EffectCardSlotView.StatusLook.Cooling : EffectCardSlotView.StatusLook.None, cooldown);
        }
    }
}
