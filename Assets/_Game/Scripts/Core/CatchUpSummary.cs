namespace Game.Core
{
    /// <summary>What OfflineCatchUp.Apply reports, consumed by the Presentation
    /// "Welcome back" card. Every gain field is a diff of two SimSnapshots, never an
    /// event tally. SPEC-economy-time.md §3.1: EnergyRestored is gone — 8 fields.</summary>
    public readonly struct CatchUpSummary
    {
        public readonly int TicksAdvanced;
        public readonly int DaysAdvanced; // TicksAdvanced / TicksPerGameDay, floor
        public readonly bool WasCapped;
        public readonly long RealSecondsAway;
        public readonly int LikesGained;
        public readonly long CashEarned;
        public readonly int FollowersGained;
        public readonly int PostsCompleted;

        public bool HasContent => TicksAdvanced > 0;

        public CatchUpSummary(
            int ticksAdvanced,
            int daysAdvanced,
            bool wasCapped,
            long realSecondsAway,
            int likesGained,
            long cashEarned,
            int followersGained,
            int postsCompleted)
        {
            TicksAdvanced = ticksAdvanced;
            DaysAdvanced = daysAdvanced;
            WasCapped = wasCapped;
            RealSecondsAway = realSecondsAway;
            LikesGained = likesGained;
            CashEarned = cashEarned;
            FollowersGained = followersGained;
            PostsCompleted = postsCompleted;
        }
    }
}
