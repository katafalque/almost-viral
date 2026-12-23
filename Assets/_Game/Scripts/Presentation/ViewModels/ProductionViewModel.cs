using System.Collections.Generic;
using Game.Core.Creation;
using Game.Core.Scoring;

namespace Game.Presentation.ViewModels
{
    /// <summary>SPEC-content-creation.md §10: 4 pip-stepper rows (Creativity/Visuals/
    /// Production/Engagement) plus a visibly locked Freshness row, in ScoreCategory
    /// order, a budget meter, and the live exact 5-pip preview. Rebuilt wholesale by
    /// <see cref="Flow.ProductionFlowState"/> on every CreationSession.ScoresChanged --
    /// simplest correct thing, no partial-update machinery.</summary>
    public sealed class ProductionViewModel
    {
        public IReadOnlyList<ProductionRowVM> Rows { get; }
        public int EffortSpent { get; }
        public int EffortBudget { get; }
        public int EffortRemaining => EffortBudget - EffortSpent;

        public ProductionViewModel(IReadOnlyList<ProductionRowVM> rows, int effortSpent, int effortBudget)
        {
            Rows = rows;
            EffortSpent = effortSpent;
            EffortBudget = effortBudget;
        }

        /// <summary>Builds all 5 rows (ScoreCategory order) from a live session's current
        /// state. Freshness's "locked" caption reuses TopicOptionVM's own Fresh/Warm/
        /// Overdone banding so the wording matches Concept exactly.</summary>
        public static ProductionViewModel Build(CreationSession session)
        {
            ScoreSet preview = session.PreviewScores();
            var rows = new List<ProductionRowVM>(5);

            for (int i = 0; i < 5; i++)
            {
                var category = (ScoreCategory)i;
                if (category == ScoreCategory.Freshness)
                {
                    string band = session.Freshness >= 9 ? "Fresh" : session.Freshness >= 5 ? "Warm" : "Overdone";
                    string caption = $"Locked - {band} (topic posted recently)";
                    rows.Add(new ProductionRowVM(category, "Freshness", true, 0, 0, preview.Freshness, caption));
                    continue;
                }

                string label = LabelFor(category);
                rows.Add(new ProductionRowVM(category, label, false, session.PointsIn(category), session.CapFor(category), preview[category], ""));
            }

            return new ProductionViewModel(rows, session.EffortSpent, session.EffortBudget);
        }

        private static string LabelFor(ScoreCategory category)
        {
            switch (category)
            {
                case ScoreCategory.Creativity: return "Creativity";
                case ScoreCategory.Visuals: return "Visuals";
                case ScoreCategory.Production: return "Production";
                case ScoreCategory.Engagement: return "Engagement";
                default: return category.ToString();
            }
        }
    }
}
