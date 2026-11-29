using System.Text;

namespace Poker_Card
{
    // 동점 승부 사유를 "키커 K > Q"처럼 한 줄로 만든다. 배너·결과 문구·로그가 같은 표현을 쓰도록 한곳에 둔다.
    public static class UiTieBreakText
    {
        private const string HighValueLabel = "높은 숫자";
        private const string KickerLabel = "키커";
        private const string HandRankLabel = "높은 족보";

        public static string Format(PokerHandComparer.TieBreak tieBreak)
        {
            switch (tieBreak.Kind)
            {
                case PokerHandComparer.TieBreakKind.HighValue:
                    return Compose(HighValueLabel, tieBreak);
                case PokerHandComparer.TieBreakKind.Kicker:
                    return Compose(KickerLabel, tieBreak);
                case PokerHandComparer.TieBreakKind.HandRank:
                    return HandRankLabel;
                default:
                    return string.Empty;
            }
        }

        private static string Compose(string label, PokerHandComparer.TieBreak tieBreak)
        {
            return new StringBuilder(label).Append(' ')
                .Append(ValueName(tieBreak.WinnerValue)).Append(" > ").Append(ValueName(tieBreak.LoserValue))
                .ToString();
        }

        private static string ValueName(int value)
        {
            switch (value)
            {
                case 14: return "A";
                case 13: return "K";
                case 12: return "Q";
                case 11: return "J";
                default: return value.ToString();
            }
        }
    }
}
