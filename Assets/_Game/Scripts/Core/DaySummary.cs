namespace Game.Core
{
    /// <summary>SPEC-economy-time.md §5.1. A closed (or in-progress, via
    /// DayRolloverService.Live) day's earnings/spend/growth -- the day-summary toast's
    /// numbers, computed once, never re-derived by Presentation.</summary>
    public readonly struct DaySummary
    {
        /// <summary>1-indexed, the day that just ended (or, for Live, today so far).</summary>
        public readonly int DisplayDay;
        public readonly long CashIn;
        public readonly long CashOut;
        public readonly int FollowerDelta;

        /// <summary>count(!piece.IsComplete) at the boundary.</summary>
        public readonly int PostsRunning;

        /// <summary>count(DaysCompleted == bal.PostLifetimeDays - 1).</summary>
        public readonly int PostsFinishingTomorrow;

        public long NetCash => CashIn - CashOut;

        public DaySummary(int displayDay, long cashIn, long cashOut, int followerDelta, int postsRunning, int postsFinishingTomorrow)
        {
            DisplayDay = displayDay;
            CashIn = cashIn;
            CashOut = cashOut;
            FollowerDelta = followerDelta;
            PostsRunning = postsRunning;
            PostsFinishingTomorrow = postsFinishingTomorrow;
        }
    }
}
