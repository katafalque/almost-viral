using Game.Core.Scoring;

namespace Game.Presentation.ViewModels
{
    /// <summary>One pip-stepper row on the Production screen, in ScoreCategory order
    /// (SPEC-content-creation.md §10). The Freshness row is always <see cref="IsLocked"/>
    /// -- it carries no Points/Cap of its own, only the topic-repeat reason caption
    /// (mirrors TopicOptionVM's Fresh/Warm/Overdone banding).</summary>
    public sealed class ProductionRowVM
    {
        public ScoreCategory Category { get; }
        public string Label { get; }
        public bool IsLocked { get; }
        public int Points { get; }
        public int Cap { get; }

        /// <summary>Live, exact 1-10 preview from CreationSession.PreviewScores() --
        /// never an estimate (SPEC-content-creation.md §6).</summary>
        public int PreviewScore { get; }

        /// <summary>Locked-row caption only (e.g. "Locked - Overdone (3/10)"); "" otherwise.</summary>
        public string LockedCaption { get; }

        public ProductionRowVM(ScoreCategory category, string label, bool isLocked, int points, int cap, int previewScore, string lockedCaption)
        {
            Category = category;
            Label = label;
            IsLocked = isLocked;
            Points = points;
            Cap = cap;
            PreviewScore = previewScore;
            LockedCaption = lockedCaption;
        }
    }
}
