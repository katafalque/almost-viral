namespace Game.Core
{
    /// <summary>Pure static time-of-day helpers over a GameClock's absolute tick count.
    /// SPEC-content-pacing.md §6. No UnityEngine reference.</summary>
    public static class GameTime
    {
        public static int TickOfDay(int totalTicks, int ticksPerGameDay)
        {
            int m = totalTicks % ticksPerGameDay;
            return m < 0 ? m + ticksPerGameDay : m;
        }

        /// <summary>tickOfDay * 24 / ticksPerGameDay.</summary>
        public static int HourOfDay(int totalTicks, int ticksPerGameDay)
        {
            return TickOfDay(totalTicks, ticksPerGameDay) * 24 / ticksPerGameDay;
        }

        /// <summary>Night = tickOfDay &gt;= NightStartTickOfDay OR tickOfDay &lt;
        /// WakeTickOfDay (wraps across midnight). Default cfg -&gt; {7, 0, 1}.</summary>
        public static bool IsNight(int totalTicks, int ticksPerGameDay, DayCycleConfig cfg)
        {
            int tickOfDay = TickOfDay(totalTicks, ticksPerGameDay);
            return tickOfDay >= cfg.NightStartTickOfDay || tickOfDay < cfg.WakeTickOfDay;
        }

        /// <summary>Ticks until totalTicks' tick-of-day next equals target — always in
        /// [1, ticksPerGameDay], never 0 (a target equal to the current tick-of-day means
        /// "wrap all the way around", not "already there").</summary>
        public static int TicksUntilTickOfDay(int totalTicks, int ticksPerGameDay, int target)
        {
            int current = TickOfDay(totalTicks, ticksPerGameDay);
            int diff = target - current;
            if (diff <= 0) diff += ticksPerGameDay;
            return diff;
        }

        /// <summary>SPEC-economy-time.md §5.2: the player-facing, 1-indexed day number.
        /// GameClock.CurrentDay (totalTicks / ticksPerGameDay) is 0-indexed internally;
        /// this is the ONLY place Core converts to the 1-indexed form players see (day
        /// summary toast, HUD clock chip). Core itself otherwise stays 0-indexed
        /// throughout.</summary>
        public static int DisplayDay(int totalTicks, int ticksPerGameDay) => totalTicks / ticksPerGameDay + 1;

        /// <summary>Not worked-example-tested; a reasonable monotonic split of the
        /// non-night span into thirds (Morning/Midday/Evening).</summary>
        public static DayPhase PhaseFor(int tickOfDay, int ticksPerGameDay, DayCycleConfig cfg)
        {
            if (tickOfDay >= cfg.NightStartTickOfDay || tickOfDay < cfg.WakeTickOfDay)
            {
                return DayPhase.Night;
            }

            int span = cfg.NightStartTickOfDay - cfg.WakeTickOfDay;
            if (span <= 0) return DayPhase.Morning;

            int offset = tickOfDay - cfg.WakeTickOfDay;
            double frac = offset / (double)span;
            if (frac < 1.0 / 3.0) return DayPhase.Morning;
            if (frac < 2.0 / 3.0) return DayPhase.Midday;
            return DayPhase.Evening;
        }
    }
}
