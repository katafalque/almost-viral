namespace Game.Core.Creation
{
    /// <summary>SPEC-content-creation.md §6. Immutable value handed to publish. PolishCardId
    /// "" == none (skip chosen or no card applied). Points is length 5, indexed by
    /// ScoreCategory -- the Freshness entry is always 0 (unallocatable).</summary>
    public readonly struct CreationPlan
    {
        public readonly string TopicId;
        public readonly string FormatId;
        public readonly string PolishCardId;
        public readonly int[] Points;

        /// <summary>SPEC-economy-costs.md §8: appended field; "" == free tier. Not read
        /// by CreationScoring -- the budget's score contribution already lives in the
        /// EffortModifiers baked into Points via CreationSession.TrySetBudgetTier.</summary>
        public readonly string BudgetTierId;

        public CreationPlan(string topicId, string formatId, string polishCardId, int[] points, string budgetTierId = "")
        {
            TopicId = topicId;
            FormatId = formatId;
            PolishCardId = polishCardId;
            Points = points;
            BudgetTierId = budgetTierId;
        }
    }
}
