using System;

namespace Game.Presentation.Views
{
    /// <summary>
    /// PLAN-room-hud-v2 Phase 4 item 2: pure static formatting for every place a
    /// creation stage costs in-game time — the cost is written in words, never a bare
    /// "+3h" suffix. Stage-commit buttons state their action + cost ("Start Production
    /// (3h)"); the Polish screen (whose cards commit the stage directly, no button)
    /// carries the same information as a caption. No UnityEngine types (the
    /// HudDockMetrics/SafeAreaMetrics precedent) so Game.Tests exercises it in EditMode.
    /// </summary>
    public static class CreationStageLabels
    {
        /// <summary>Phase 4 item 1: one-line legend above the Production allocation
        /// rows explaining the per-row number model ("4 pts" ... "→ 7/10").
        /// U+2192 is covered by monogram-extended.ttf (verified in the font's cmap).</summary>
        public const string PointsLegend = "points → projected score";

        /// <summary>Commit-button label for the two stages that have commit buttons.
        /// stageIndex is the stage being committed: 0 = Concept (leads to Production),
        /// 1 = Production (leads to Polish). A gear-zeroed stage (effectiveTicks 0)
        /// drops the cost suffix instead of printing "(0h)".</summary>
        public static string CommitLabel(int stageIndex, int effectiveTicks, int hoursPerTick)
        {
            string next;
            switch (stageIndex)
            {
                case 0: next = "Production"; break;
                case 1: next = "Polish"; break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stageIndex), stageIndex,
                        "only stages 0 (Concept) and 1 (Production) have commit buttons; Polish commits via card pick");
            }

            return effectiveTicks > 0
                ? $"Start {next} ({effectiveTicks * hoursPerTick}h)"
                : $"Start {next}";
        }

        /// <summary>Polish has no commit button — tapping a card commits the stage
        /// (SPEC-content-creation.md §10). This caption under the screen title states
        /// that action's time cost in words.</summary>
        public static string PolishCostCaption(int effectiveTicks, int hoursPerTick)
        {
            return effectiveTicks > 0
                ? $"Picking a move finishes the edit ({effectiveTicks * hoursPerTick}h)"
                : "Picking a move finishes the edit (no time)";
        }

        /// <summary>Phase 4 item 1 number model: the stepper shows allocated points
        /// only ("4 pts") — the cap lives in the fill bar, the projection in
        /// <see cref="ProjectedScoreLabel"/>.</summary>
        public static string PointsLabel(int points) => points == 1 ? "1 pt" : $"{points} pts";

        /// <summary>Right-aligned projected score with the tiny arrow ("→ 7/10"),
        /// explained once by <see cref="PointsLegend"/>.</summary>
        public static string ProjectedScoreLabel(int score) => $"→ {score}/10";

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2: the running-cost chip shown
        /// through all 3 creation-flow stages (SPEC-economy-costs.md §9 — "a — $X chip
        /// in the modal header from Concept onward"). "— FREE" at $0 rather than a bare
        /// "— $0", which reads like a pricing glitch on the anti-softlock floor.</summary>
        public static string RunningCostLabel(long cost) => cost <= 0 ? "— FREE" : $"— ${cost}";

        /// <summary>SPEC-economy-costs.md §9: "the Post button reads POST · −$80."
        /// "POST" alone (no suffix) at $0 -- the anti-softlock floor shouldn't read as
        /// "spending negative zero dollars".</summary>
        public static string PostButtonLabel(long cost) => cost <= 0 ? "POST" : $"POST · −${cost}";
    }
}
