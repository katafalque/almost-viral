namespace Game.Presentation.ViewModels
{
    /// <summary>PLAN-economy-pacing-v2 Phase 4 item 3: one row in the hustle picker
    /// (SPEC-economy-income.md §8 — "hours, pay, the rotating flavor line, and
    /// TicksRemainingToday. Unavailable hustles show WHY... never just grey out.").</summary>
    public sealed class HustleRowVM
    {
        public string HustleId { get; }
        public string DisplayName { get; }
        public string FlavorLine { get; }
        public string HoursLabel { get; }
        public string PayLabel { get; }
        public bool IsAvailable { get; }

        /// <summary>"" when IsAvailable is true.</summary>
        public string UnavailableReason { get; }

        public HustleRowVM(string hustleId, string displayName, string flavorLine, string hoursLabel,
            string payLabel, bool isAvailable, string unavailableReason)
        {
            HustleId = hustleId;
            DisplayName = displayName;
            FlavorLine = flavorLine;
            HoursLabel = hoursLabel;
            PayLabel = payLabel;
            IsAvailable = isAvailable;
            UnavailableReason = unavailableReason;
        }
    }
}
