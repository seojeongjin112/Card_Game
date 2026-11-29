using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Effect_Card
{
    // 액티브의 쿨타임을 줄이거나 바로 다시 쓰게 해 주는 유틸·특수 효과를 처리한다.
    public class EffectUtilityHandler
    {
        // 계략은 방해 카드를 이만큼 이상 장착했을 때만 발동한다.
        private const int SchemeMinDisruptCards = 3;

        // 재정비: 방금 쓴 카드를 뺀 내 액티브 중 쿨타임이 가장 긴 1장을 줄인다. 대상이 없으면 null.
        public EffectCardData ApplyRefit(EffectCardData card, EffectCardData usedCard, EffectActiveTracker ownTracker)
        {
            foreach (var effect in card.Effects)
            {
                if (effect.Kind != EffectKind.Refit)
                {
                    continue;
                }

                EffectCardData target = null;
                foreach (var cooling in ownTracker.GetCoolingCards())
                {
                    if (cooling != usedCard && (target == null || ownTracker.GetCooldown(cooling) > ownTracker.GetCooldown(target)))
                    {
                        target = cooling;
                    }
                }

                if (target != null)
                {
                    ownTracker.AdjustCooldown(target, -(int)effect.Value);
                }

                return target;
            }

            return null;
        }

        // 신속: 턴이 시작될 때 쿨타임 중인 내 액티브 1장을 무작위로 골라 줄인다. 여러 장 장착해도 한 번만 발동한다.
        public EffectCardData ApplyHaste(IReadOnlyList<EffectCardData> passives, EffectActiveTracker ownTracker)
        {
            var effect = FindEffect(passives, EffectKind.Haste);
            if (effect == null)
            {
                return null;
            }

            var candidates = ownTracker.GetCoolingCards();
            if (candidates.Count == 0)
            {
                return null;
            }

            var target = candidates[Random.Range(0, candidates.Count)];
            ownTracker.AdjustCooldown(target, -(int)effect.Value);
            return target;
        }

        // 계략: 방해 카드를 3장 이상 장착했으면 턴이 시작될 때 쿨타임 중인 방해 액티브를 모두 줄인다. 발동했으면 true.
        public bool ApplyScheme(IReadOnlyList<EffectCardData> passives, IReadOnlyList<EffectCardData> equipped, EffectActiveTracker ownTracker)
        {
            var effect = FindEffect(passives, EffectKind.Scheme);
            if (effect == null)
            {
                return false;
            }

            int disruptCount = 0;
            foreach (var card in equipped)
            {
                if (card.Category.HasFlag(EffectCategory.Disrupt))
                {
                    disruptCount++;
                }
            }

            if (disruptCount < SchemeMinDisruptCards)
            {
                return false;
            }

            bool applied = false;
            foreach (var card in new List<EffectCardData>(ownTracker.GetCoolingCards()))
            {
                if (card.Category.HasFlag(EffectCategory.Disrupt))
                {
                    applied |= ownTracker.AdjustCooldown(card, -(int)effect.Value);
                }
            }

            return applied;
        }

        // 순환: 액티브를 쓴 직후 호출한다. 발동하면 쿨타임이 사라져 그 액티브를 바로 다시 쓸 수 있다.
        public bool TryRecycle(EffectCardData usedCard, IReadOnlyList<EffectCardData> passives, EffectActiveTracker ownTracker)
        {
            foreach (var passive in passives)
            {
                foreach (var effect in passive.Effects)
                {
                    if (effect.Kind == EffectKind.Recycle && Roll(effect.Chance))
                    {
                        ownTracker.ResetUse(usedCard);
                        return true;
                    }
                }
            }

            return false;
        }

        // 마법 거울: 복제할 카드를 돌려준다. 아직 쓴 액티브가 없으면 null이라 거울을 쓰지 않은 것으로 처리해야 한다.
        public EffectCardData GetMirrorTarget(EffectActiveTracker ownTracker)
        {
            return ownTracker.LastUsed;
        }

        private static EffectEntry FindEffect(IReadOnlyList<EffectCardData> passives, EffectKind kind)
        {
            foreach (var passive in passives)
            {
                foreach (var effect in passive.Effects)
                {
                    if (effect.Kind == kind)
                    {
                        return effect;
                    }
                }
            }

            return null;
        }

        private static bool Roll(float chancePercent)
        {
            if (chancePercent >= 100f)
            {
                return true;
            }

            return chancePercent > 0f && Random.Range(0f, 100f) < chancePercent;
        }
    }
}
