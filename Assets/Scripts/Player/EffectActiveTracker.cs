using System;
using System.Collections.Generic;

namespace Effect_Card
{
    // 액티브마다 남은 쿨타임을 센다. 쓰면 카드의 쿨타임만큼 잠기고, 턴이 시작될 때마다 1씩 풀린다.
    public class EffectActiveTracker
    {
        private readonly EffectInventory _inventory;
        private readonly Dictionary<EffectCardData, int> _cooldowns = new Dictionary<EffectCardData, int>();
        private readonly HashSet<EffectCardData> _usedThisRound = new HashSet<EffectCardData>();
        private readonly List<EffectCardData> _coolingBuffer = new List<EffectCardData>();

        // 마법 거울이 복제할 대상. 거울 자신은 기록하지 않아 거울을 연달아 써도 원본 효과가 유지된다.
        public EffectCardData LastUsed { get; private set; }

        public event Action<EffectCardData> Used;

        public EffectActiveTracker(EffectInventory inventory)
        {
            _inventory = inventory;
        }

        // 저장용. 쿨타임이 남은 카드와 남은 턴.
        public IReadOnlyDictionary<EffectCardData, int> Cooldowns => _cooldowns;

        // 이어하기: 라운드 시작 때의 쿨타임과 마법 거울 대상을 되돌린다. 이번 라운드 사용 기록은 비어 있는 상태다.
        public void Restore(IEnumerable<KeyValuePair<EffectCardData, int>> cooldowns, EffectCardData lastUsed)
        {
            _cooldowns.Clear();
            foreach (var pair in cooldowns)
            {
                if (pair.Value > 0)
                {
                    _cooldowns[pair.Key] = pair.Value;
                }
            }

            _usedThisRound.Clear();
            LastUsed = lastUsed;
        }

        public int GetCooldown(EffectCardData card)
        {
            return _cooldowns.TryGetValue(card, out int turns) ? turns : 0;
        }

        public bool IsCooling(EffectCardData card)
        {
            return GetCooldown(card) > 0;
        }

        public bool WasUsedThisRound(EffectCardData card)
        {
            return _usedThisRound.Contains(card);
        }

        // 지금 장착 중이면서 쿨타임이 남은 카드들. 버린 카드의 쿨타임은 의미가 없으므로 빼고 돌려준다.
        public IReadOnlyList<EffectCardData> GetCoolingCards()
        {
            _coolingBuffer.Clear();
            foreach (var pair in _cooldowns)
            {
                if (pair.Value > 0 && _inventory.IsEquipped(pair.Key))
                {
                    _coolingBuffer.Add(pair.Key);
                }
            }

            return _coolingBuffer;
        }

        public bool CanUse(EffectCardData card)
        {
            return card.IsActive && _inventory.IsEquipped(card) && !IsCooling(card);
        }

        public bool TryUse(EffectCardData card)
        {
            if (!CanUse(card))
            {
                return false;
            }

            // 쿨타임이 0으로 잘못 들어간 카드도 같은 턴에 무한히 쓰지 못하게 최소 1턴은 잠근다.
            _cooldowns[card] = Math.Max(1, card.Cooldown);
            _usedThisRound.Add(card);
            if (!card.HasEffect(Core.EffectKind.Mirror))
            {
                LastUsed = card;
            }

            Used?.Invoke(card);
            return true;
        }

        // 순환 패시브가 발동하면 쿨타임을 없애 바로 다시 쓸 수 있게 한다.
        public void ResetUse(EffectCardData card)
        {
            _cooldowns.Remove(card);
        }

        // 첫 턴에는 걸린 쿨타임이 없으므로 매 턴 시작마다 줄여도 프로토타입("2턴부터 -1")과 결과가 같다.
        public void StartRound()
        {
            _usedThisRound.Clear();
            foreach (var card in new List<EffectCardData>(_cooldowns.Keys))
            {
                AdjustCooldown(card, -1);
            }
        }

        // 신속·재정비·계략처럼 쿨타임을 직접 줄이는 효과가 쓴다. 쿨타임이 없는 카드는 대상이 아니다.
        public bool AdjustCooldown(EffectCardData card, int delta)
        {
            if (!_cooldowns.TryGetValue(card, out int turns))
            {
                return false;
            }

            turns += delta;
            if (turns <= 0)
            {
                _cooldowns.Remove(card);
            }
            else
            {
                _cooldowns[card] = turns;
            }

            return true;
        }
    }
}
