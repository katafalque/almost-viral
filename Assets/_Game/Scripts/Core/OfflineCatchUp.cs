using System;

namespace Game.Core
{
    /// <summary>
    /// Offline catch-up v1 (SPEC-energy.md §5). Drives GameClock.AdvanceTicks — never
    /// Advance(elapsedSeconds), which would leave the un-drained accumulator parked at
    /// the cap (GameClockTests.Advance_LongStall…) and fast-forward per-frame on the
    /// next real Advance call. Because AdvanceTicks fires the identical Ticked/
    /// DayAdvanced path as online play, "catch-up == online play tick-for-tick" is
    /// structural (test 16), and Apply is a pure function of (state, elapsedMs) because
    /// it diffs two SimSnapshots rather than tallying events (test 17).
    /// </summary>
    public static class OfflineCatchUp
    {
        /// <summary>
        /// elapsedMs &lt;= 0 (device clock moved backwards) -&gt; 0. Otherwise
        /// floor(elapsedMs / (realSecondsPerTick * 1000)), clamped to
        /// [0, GameClock.MaxTicksPerAdvance].
        /// </summary>
        public static int TicksFor(long elapsedMs, double realSecondsPerTick)
        {
            long raw = RawTicks(elapsedMs, realSecondsPerTick);
            if (raw < 0) return 0;
            return raw > GameClock.MaxTicksPerAdvance ? GameClock.MaxTicksPerAdvance : (int)raw;
        }

        private static bool WasCapped(long elapsedMs, double realSecondsPerTick)
        {
            return RawTicks(elapsedMs, realSecondsPerTick) > GameClock.MaxTicksPerAdvance;
        }

        private static long RawTicks(long elapsedMs, double realSecondsPerTick)
        {
            if (elapsedMs <= 0) return 0;
            return (long)Math.Floor(elapsedMs / (realSecondsPerTick * 1000.0));
        }

        /// <summary>Snapshot -&gt; AdvanceTicks -&gt; diff. Speed is ignored — catch-up is
        /// always 1x (SPEC-energy.md §5.1).</summary>
        public static CatchUpSummary Apply(SimulationFacade facade, long elapsedRealMs)
        {
            double realSecondsPerTick = facade.Clock.RealSecondsPerTick;
            int ticksRequested = TicksFor(elapsedRealMs, realSecondsPerTick);
            bool wasCapped = WasCapped(elapsedRealMs, realSecondsPerTick);
            long realSecondsAway = elapsedRealMs > 0 ? elapsedRealMs / 1000L : 0L;

            SimSnapshot before = SimSnapshot.Capture(facade.State);
            int ticksAdvanced = facade.Clock.AdvanceTicks(ticksRequested);
            SimSnapshot after = SimSnapshot.Capture(facade.State);

            return new CatchUpSummary(
                ticksAdvanced,
                ticksAdvanced / facade.Clock.TicksPerGameDay,
                wasCapped,
                realSecondsAway,
                (int)(after.TotalLikes - before.TotalLikes),
                after.Cash - before.Cash,
                after.Followers - before.Followers,
                after.CompletedPosts - before.CompletedPosts);
        }
    }
}
