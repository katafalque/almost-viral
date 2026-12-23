using System;

namespace Game.Presentation.Views
{
    /// <summary>
    /// SPEC-ui-layout-v2.md §4.4/§10.1: pure copy formatting for the two app-shell chips
    /// (reach %, "curve running" day counter). No <c>UnityEngine</c> reference.
    /// <see cref="AppShellView"/> is the only caller.
    /// </summary>
    public static class ShellChipText
    {
        /// <summary>"" for 0 (chip hidden) — mirrors HomeScreenView.SetBoostBadge's old
        /// sign formatting exactly (<c>+30% REACH</c> / <c>-20% REACH</c>).</summary>
        public static string ChipLabel(int percent)
        {
            if (percent == 0) return "";
            string sign = percent > 0 ? "+" : "-";
            return $"{sign}{Math.Abs(percent)}% REACH";
        }

        /// <summary>"" for 0 — the tooltip is never shown in that case (chip itself is
        /// hidden by <see cref="NavPolicy.AreShellChipsVisible"/>'s slot-priority rule).</summary>
        public static string TooltipBody(int percent)
        {
            if (percent == 0) return "";
            return percent > 0
                ? $"Your next post reaches {percent}% more people."
                : $"Your next post reaches {Math.Abs(percent)}% fewer people.";
        }

        public static string DayLabel(int dayIndex, int totalDays) => $"DAY {dayIndex}/{totalDays}";

        /// <summary>SPEC-content-pacing.md §7: "BURNOUT — FRESH IN {n}h" — n is
        /// Pacing.TicksUntilFresh already converted to hours by the caller
        /// (TicksUntilFresh * hoursPerTick, since ShellChipText has no Game.Core
        /// reference).</summary>
        public static string BurnoutLabel(int hoursUntilFresh) => $"BURNOUT — FRESH IN {hoursUntilFresh}h";
    }
}
