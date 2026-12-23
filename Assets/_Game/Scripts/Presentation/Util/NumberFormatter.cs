using System;
using System.Globalization;

namespace Game.Presentation.Util
{
    /// <summary>
    /// Shared K/M/B number formatter for follower counts and like counters.
    /// e.g. 1200 -> "1.2K", 3400000 -> "3.4M".
    /// </summary>
    public static class NumberFormatter
    {
        public static string FormatCount(long value)
        {
            if (value < 0) return "-" + FormatCount(-value);
            if (value < 1000) return value.ToString(CultureInfo.InvariantCulture);
            if (value < 1_000_000) return FormatScaled(value, 1000.0) + "K";
            if (value < 1_000_000_000) return FormatScaled(value, 1_000_000.0) + "M";
            return FormatScaled(value, 1_000_000_000.0) + "B";
        }

        private static string FormatScaled(long value, double divisor)
        {
            double scaled = value / divisor;
            double rounded = Math.Round(scaled, 1, MidpointRounding.AwayFromZero);
            return rounded.ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Digit-grouped exact count (e.g. 1248 -> "1,248"), never compacted. Used for
        /// the top-bar hero follower stat per the design reference (home_full.png shows
        /// "1,248", not "1.2K" — compact notation there is reserved for post-card like
        /// counts per HANDOFF-phase1's "Data binding" note).
        /// </summary>
        public static string FormatExact(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>SPEC-milestones.md §7.1 (F4): exact digits below 1,000,000 (the
        /// Stage-1 design), compacted at/above 1,000,000 — the HUD bar has no room for
        /// "1,000,000" (9 glyphs) once the title shares row 2. HUD follower counter
        /// only; every other exact-count display is untouched.</summary>
        public static string FormatHudFollowers(long value)
        {
            return value < 1_000_000 ? FormatExact(value) : FormatCount(value);
        }

        /// <summary>
        /// SPEC-energy.md §5.5: humanized real-seconds-away for the "Welcome back"
        /// card subtitle ("5 minutes" / "2 hours" / "3 days"). Single coarsest unit,
        /// floor, singular/plural — this is a player-facing "how long were you gone"
        /// gist, not a precise duration.
        /// </summary>
        public static string FormatDuration(long seconds)
        {
            if (seconds < 0) seconds = 0;
            if (seconds < 60) return Plural(Math.Max(1, seconds), "second");
            long minutes = seconds / 60;
            if (minutes < 60) return Plural(minutes, "minute");
            long hours = minutes / 60;
            if (hours < 24) return Plural(hours, "hour");
            long days = hours / 24;
            return Plural(days, "day");
        }

        private static string Plural(long count, string unit)
        {
            return count + " " + unit + (count == 1 ? "" : "s");
        }
    }
}
