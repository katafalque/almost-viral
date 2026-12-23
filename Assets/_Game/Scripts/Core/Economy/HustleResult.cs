namespace Game.Core.Economy
{
    /// <summary>SPEC-economy-income.md §6. Why TryWork refused, when it did.</summary>
    public enum HustleBlockReason
    {
        None,
        UnknownHustle,
        DailyCapReached,
        Exhausted,
        FollowerWindow,
        CreationInProgress,
    }

    /// <summary>SPEC-economy-income.md §6. On a blocked attempt nothing in GameState is
    /// mutated and no ticks advance -- mirrors PublishAttempt.</summary>
    public readonly struct HustleResult
    {
        public readonly bool Success;
        public readonly HustleBlockReason Reason;
        public readonly long Paid;
        public readonly int TicksSpent;
        public readonly int FlavorIndex;

        public HustleResult(bool success, HustleBlockReason reason, long paid, int ticksSpent, int flavorIndex)
        {
            Success = success;
            Reason = reason;
            Paid = paid;
            TicksSpent = ticksSpent;
            FlavorIndex = flavorIndex;
        }
    }
}
