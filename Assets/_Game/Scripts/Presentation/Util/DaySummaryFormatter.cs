using System;
using System.Text;
using Game.Core;

namespace Game.Presentation.Util
{
    /// <summary>SPEC-economy-time.md §5.5: formats a DaySummary into the day-summary
    /// toast's exact 3-4 line content. Core supplies the numbers; this is the only
    /// place they become copy.</summary>
    public static class DaySummaryFormatter
    {
        public static string Format(DaySummary summary)
        {
            var sb = new StringBuilder();
            sb.Append($"DAY {summary.DisplayDay} WRAPPED");

            string line2 = null;
            if (summary.CashIn > 0 && summary.CashOut > 0)
            {
                line2 = $"+${NumberFormatter.FormatCount(summary.CashIn)} in · −${NumberFormatter.FormatCount(summary.CashOut)} out";
            }
            else if (summary.CashIn > 0)
            {
                line2 = $"+${NumberFormatter.FormatCount(summary.CashIn)} in";
            }
            else if (summary.CashOut > 0)
            {
                line2 = $"−${NumberFormatter.FormatCount(summary.CashOut)} out";
            }
            if (line2 != null) sb.Append('\n').Append(line2);

            string line3 = summary.FollowerDelta == 0
                ? "no new followers"
                : $"{(summary.FollowerDelta > 0 ? "+" : "−")}{Math.Abs(summary.FollowerDelta)} followers";
            sb.Append('\n').Append(line3);

            string line4;
            if (summary.PostsRunning == 0)
            {
                line4 = "Nothing running";
            }
            else
            {
                string postWord = summary.PostsRunning == 1 ? "post" : "posts";
                line4 = summary.PostsFinishingTomorrow > 0
                    ? $"{summary.PostsRunning} {postWord} running · {summary.PostsFinishingTomorrow} finishing tomorrow"
                    : $"{summary.PostsRunning} {postWord} running";
            }
            sb.Append('\n').Append(line4);

            return sb.ToString();
        }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 4 (carried forward from P2b
        /// deviation 7): just the "DAY {n}" token, for ToastView's separate pop-able
        /// label. <see cref="Format"/> itself is left byte-identical -- nothing else in
        /// the project consumes it, but it is the spec-quoted exact toast content and
        /// stays the single source of truth for what the toast SAYS.</summary>
        public static string DayToken(DaySummary summary) => $"DAY {summary.DisplayDay}";

        /// <summary>" WRAPPED" plus lines 2-4 of <see cref="Format"/> -- i.e. Format's
        /// output with the leading DayToken stripped, for the static label that sits
        /// beside the popped day-token label.</summary>
        public static string FormatBodyAfterDayToken(DaySummary summary)
        {
            string full = Format(summary);
            string token = DayToken(summary);
            return full.StartsWith(token, StringComparison.Ordinal) ? full.Substring(token.Length) : full;
        }
    }
}
