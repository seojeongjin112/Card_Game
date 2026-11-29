using System;
using System.Collections.Generic;

namespace Poker_Card
{
    public class PokerBestHandChooser
    {
        private readonly PokerHandEvaluator _evaluator;

        public PokerBestHandChooser(PokerHandEvaluator evaluator)
        {
            _evaluator = evaluator;
        }

        // 점수가 같으면 숫자·키커가 높은 조합을 고른다. 동점일 때 정산이 그것으로 승부를 가르기 때문이다.
        public PokerBestHand Choose(IReadOnlyList<PokerCardData> hand)
        {
            if (hand == null || hand.Count < PokerHandEvaluator.HandSize)
            {
                throw new ArgumentException($"최고 족보를 고르려면 최소 {PokerHandEvaluator.HandSize}장이 필요하다.", nameof(hand));
            }

            var picked = new List<PokerCardData>(PokerHandEvaluator.HandSize);
            PokerBestHand? best = null;
            Search(hand, 0, picked, ref best);
            return best.Value;
        }

        private void Search(IReadOnlyList<PokerCardData> hand, int start, List<PokerCardData> picked, ref PokerBestHand? best)
        {
            if (picked.Count == PokerHandEvaluator.HandSize)
            {
                var result = _evaluator.Evaluate(picked);
                if (best == null || result.Score > best.Value.Result.Score
                    || (result.Score == best.Value.Result.Score && PokerHandComparer.Compare(result, best.Value.Result) > 0))
                {
                    best = new PokerBestHand(new List<PokerCardData>(picked), result);
                }

                return;
            }

            int remainingNeeded = PokerHandEvaluator.HandSize - picked.Count;
            for (int i = start; i <= hand.Count - remainingNeeded; i++)
            {
                picked.Add(hand[i]);
                Search(hand, i + 1, picked, ref best);
                picked.RemoveAt(picked.Count - 1);
            }
        }
    }
}
