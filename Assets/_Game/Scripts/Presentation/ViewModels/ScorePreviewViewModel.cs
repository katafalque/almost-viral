using Game.Core.Scoring;
using UnityEngine;

namespace Game.Presentation.ViewModels
{
    /// <summary>SPEC-content-scores.md §7 / SPEC-content-creation.md §10: grows from 3
    /// rows to 5 (ScoreCategory order: Creativity/Freshness/Visuals/Production/
    /// Engagement). The headline number is S (3-30, post-burnout), never the raw pip
    /// total -- Spec C's own worked example (Creation 2) shows a post with MORE raw
    /// pips scoring meaningfully lower once weighted, and the UI must not teach the
    /// wrong lesson.</summary>
    public sealed class ScorePreviewViewModel
    {
        public string TopicName { get; }
        public Sprite TopicIcon { get; }

        /// <summary>The 5 categories as actually crafted (pre-burnout) -- what the pip
        /// rows render.</summary>
        public ScoreSet Scores { get; }

        /// <summary>3-30, pre-burnout (ScoreWeighting.ScoreSum).</summary>
        public int SRaw { get; }

        /// <summary>3-30, post-burnout (PacingService.ApplyBurnout). Equals SRaw when
        /// BurnoutPermille == 1000 (no tax).</summary>
        public int SEffective { get; }

        public int BurnoutPermille { get; }
        public bool IsBurnoutApplied => BurnoutPermille < 1000;

        public string OverallLabel { get; }
        public bool IsTrending { get; }
        public int NextPostReachBonusPercent { get; }

        /// <summary>0-1000 (SPEC-content-mastery.md §8's "HYPE CHANCE nn%" chip is
        /// HypeChancePermille / 10.0). 0 when Mastery is unavailable.</summary>
        public int HypeChancePermille { get; }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2: SPEC-economy-costs.md §9 --
        /// "the Post button reads POST · −$80." Captured by PolishFlowState from
        /// CreationSession.CurrentCost BEFORE Facade.CancelCreation() disposes the
        /// session (the same instant the plan itself is frozen into PendingPlan).</summary>
        public long FinalCostCash { get; }

        public ScorePreviewViewModel(string topicName, Sprite topicIcon, ScoreSet scores, int sRaw, int sEffective,
            int burnoutPermille, bool isTrending, int nextPostReachBonusPercent, int hypeChancePermille, long finalCostCash)
        {
            TopicName = topicName;
            TopicIcon = topicIcon;
            Scores = scores;
            SRaw = sRaw;
            SEffective = sEffective;
            BurnoutPermille = burnoutPermille;
            IsTrending = isTrending;
            NextPostReachBonusPercent = nextPostReachBonusPercent;
            HypeChancePermille = hypeChancePermille;
            FinalCostCash = finalCostCash;

            int s = sEffective;
            OverallLabel = s <= 9 ? "Rough"
                : s <= 15 ? "Okay"
                : s <= 21 ? "Solid"
                : s <= 26 ? "Great"
                : "Banger";
        }
    }
}
