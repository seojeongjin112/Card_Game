using System.Collections.Generic;
using Core;

namespace Poker_Card
{
    public readonly struct PokerHandResult
    {
        private static readonly int[] NoValues = new int[0];

        private readonly IReadOnlyList<int> _tieValues;

        public HandRank HandRank { get; }
        public string Name { get; }
        public int Score { get; }

        // 점수가 같을 때 승부를 가르는 숫자들. 많이 나온 숫자 먼저, 같으면 큰 숫자 먼저(스트레이트는 가장 높은 숫자 하나).
        public IReadOnlyList<int> TieValues => _tieValues ?? NoValues;

        public PokerHandResult(HandRank handRank, string name, int score, IReadOnlyList<int> tieValues = null)
        {
            HandRank = handRank;
            Name = name;
            Score = score;
            _tieValues = tieValues;
        }

        // 효과로 점수만 바뀐 결과를 만들 때 동점 비교 정보는 그대로 가져가야 한다.
        public PokerHandResult WithScore(int score)
        {
            return new PokerHandResult(HandRank, Name, score, _tieValues);
        }
    }
}
