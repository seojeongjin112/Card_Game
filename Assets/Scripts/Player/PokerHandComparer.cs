using Core;

namespace Poker_Card
{
    // 점수가 같을 때 족보 → 숫자 → 키커 순으로 비교한다. 모두 같아야만 무승부다.
    public static class PokerHandComparer
    {
        public readonly struct TieBreak
        {
            // 양수면 첫 번째 패가 강하고, 0이면 완전히 같다.
            public int Sign { get; }

            // 승부가 갈린 자리. 족보 자체가 달랐는지, 첫 숫자인지, 그 뒤 키커인지를 문구로 구분하는 데 쓴다.
            public TieBreakKind Kind { get; }
            public HandRank WinnerRank { get; }
            public HandRank LoserRank { get; }
            public int WinnerValue { get; }
            public int LoserValue { get; }

            public TieBreak(int sign, TieBreakKind kind, HandRank winnerRank, HandRank loserRank, int winnerValue, int loserValue)
            {
                Sign = sign;
                Kind = kind;
                WinnerRank = winnerRank;
                LoserRank = loserRank;
                WinnerValue = winnerValue;
                LoserValue = loserValue;
            }
        }

        public enum TieBreakKind
        {
            None,
            HandRank,
            HighValue,
            Kicker
        }

        public static int Compare(PokerHandResult a, PokerHandResult b)
        {
            return Break(a, b).Sign;
        }

        public static TieBreak Break(PokerHandResult a, PokerHandResult b)
        {
            if (a.HandRank != b.HandRank)
            {
                bool aWins = a.HandRank > b.HandRank;
                var winner = aWins ? a : b;
                var loser = aWins ? b : a;
                return new TieBreak(aWins ? 1 : -1, TieBreakKind.HandRank, winner.HandRank, loser.HandRank, 0, 0);
            }

            var av = a.TieValues;
            var bv = b.TieValues;
            int count = av.Count > bv.Count ? av.Count : bv.Count;
            for (int i = 0; i < count; i++)
            {
                int x = i < av.Count ? av[i] : 0;
                int y = i < bv.Count ? bv[i] : 0;
                if (x == y)
                {
                    continue;
                }

                var kind = i == 0 ? TieBreakKind.HighValue : TieBreakKind.Kicker;
                return x > y
                    ? new TieBreak(1, kind, a.HandRank, b.HandRank, x, y)
                    : new TieBreak(-1, kind, b.HandRank, a.HandRank, y, x);
            }

            return new TieBreak(0, TieBreakKind.None, a.HandRank, b.HandRank, 0, 0);
        }
    }
}
