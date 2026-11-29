using System.Collections.Generic;
using Core;
using Effect_Card;

namespace Poker_Card
{
    // 살아 있는 전투 객체 ↔ 저장본 사이를 옮겨 적는다. 카드는 (문양, 숫자)로 적고 읽을 때 데이터베이스에서 다시 찾는다.
    public static class BattleSaveMapper
    {
        public static BattleSaveData Capture(EnemyDifficulty difficulty, int round, EffectBattleCoordinator coordinator,
            IReadOnlyList<PokerCardData> playerHand, IReadOnlyList<PokerCardData> enemyHand)
        {
            var data = new BattleSaveData { Difficulty = difficulty, Round = round };
            CaptureSide(data.Player, coordinator.Player, playerHand);
            CaptureSide(data.Enemy, coordinator.Enemy, enemyHand);
            return data;
        }

        // 하나라도 카드를 찾지 못하면 저장본이 지금 데이터와 맞지 않는 것이므로 false를 돌려 새 게임으로 시작하게 한다.
        public static bool Apply(BattleSaveData data, EffectBattleCoordinator coordinator, EffectCardDatabase effects)
        {
            return ApplySide(data.Player, coordinator.Player, effects) && ApplySide(data.Enemy, coordinator.Enemy, effects);
        }

        public static bool TryFindHand(List<CardKey> keys, PokerCardDatabase database, out List<PokerCardData> hand)
        {
            hand = new List<PokerCardData>(keys.Count);
            foreach (var key in keys)
            {
                PokerCardData found = null;
                foreach (var card in database.Cards)
                {
                    if (card.Suit == key.Suit && card.Rank == key.Rank)
                    {
                        found = card;
                        break;
                    }
                }

                if (found == null)
                {
                    return false;
                }

                hand.Add(found);
            }

            return hand.Count > 0;
        }

        private static void CaptureSide(BattleSideSave save, EffectSideContext side, IReadOnlyList<PokerCardData> hand)
        {
            var state = side.State;
            save.Hp = state.Hp;
            save.Shield = state.Shield;
            save.Immune = state.IsImmune;
            save.UndyingUsed = state.UndyingUsed;
            save.StormRounds = state.StormRounds;
            save.PendingConfuse = state.HasPendingConfuse;
            foreach (var dot in state.Dots)
            {
                save.Dots.Add(new DotSave(dot.Damage, dot.Turns, dot.Source != null, dot.Source != null ? Key(dot.Source) : default));
            }

            AddKeys(save.Pool, side.Inventory.Pool);
            AddKeys(save.Equipped, side.Inventory.Equipped);
            foreach (var pair in side.Tracker.Cooldowns)
            {
                save.Cooldowns.Add(new CooldownSave(Key(pair.Key), pair.Value));
            }

            save.HasLastUsed = side.Tracker.LastUsed != null;
            if (save.HasLastUsed)
            {
                save.LastUsed = Key(side.Tracker.LastUsed);
            }

            AddKeys(save.Revealed, side.RevealedActives);
            AddKeys(save.DraftOffer, side.Draft.Offer);
            save.SmeltStack = side.SmeltStack;
            save.CounterBonus = side.CounterBonus;
            save.ExtraRerolls = side.ExtraRerolls;
            if (hand != null)
            {
                foreach (var card in hand)
                {
                    save.PokerHand.Add(new CardKey(card.Suit, card.Rank));
                }
            }
        }

        private static bool ApplySide(BattleSideSave save, EffectSideContext side, EffectCardDatabase effects)
        {
            if (!TryFind(save.Pool, effects, out var pool) || !TryFind(save.Equipped, effects, out var equipped)
                || !TryFind(save.Revealed, effects, out var revealed) || !TryFind(save.DraftOffer, effects, out var offer))
            {
                return false;
            }

            var dots = new List<CombatantState.DotEffect>();
            foreach (var dot in save.Dots)
            {
                var source = dot.HasSource ? effects.Find(dot.Source.Suit, dot.Source.Rank) : null;
                dots.Add(new CombatantState.DotEffect(dot.Damage, dot.Turns, source));
            }

            var cooldowns = new List<KeyValuePair<EffectCardData, int>>();
            foreach (var cooldown in save.Cooldowns)
            {
                var card = effects.Find(cooldown.Card.Suit, cooldown.Card.Rank);
                if (card != null)
                {
                    cooldowns.Add(new KeyValuePair<EffectCardData, int>(card, cooldown.Turns));
                }
            }

            side.State.Restore(save.Hp, save.Shield, save.Immune, save.UndyingUsed, save.StormRounds, save.PendingConfuse, dots);
            side.Inventory.Restore(pool, equipped);
            side.Tracker.Restore(cooldowns, save.HasLastUsed ? effects.Find(save.LastUsed.Suit, save.LastUsed.Rank) : null);
            side.Draft.RestoreOffer(offer);
            side.RevealedActives.Clear();
            side.RevealedActives.UnionWith(revealed);
            side.UsedThisRound.Clear();
            side.SmeltStack = save.SmeltStack;
            side.CounterBonus = save.CounterBonus;
            side.UtilityUses = 0;
            side.ExtraRerolls = save.ExtraRerolls;
            return true;
        }

        private static bool TryFind(List<CardKey> keys, EffectCardDatabase effects, out List<EffectCardData> cards)
        {
            cards = new List<EffectCardData>(keys.Count);
            foreach (var key in keys)
            {
                var card = effects.Find(key.Suit, key.Rank);
                if (card == null)
                {
                    return false;
                }

                cards.Add(card);
            }

            return true;
        }

        private static void AddKeys(List<CardKey> keys, IEnumerable<EffectCardData> cards)
        {
            foreach (var card in cards)
            {
                keys.Add(Key(card));
            }
        }

        private static CardKey Key(EffectCardData card)
        {
            return new CardKey(card.Suit, card.Rank);
        }
    }
}
