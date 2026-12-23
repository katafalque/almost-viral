using System;
using Game.Presentation.ViewModels;
using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // PLAN-room-hud-v2 Phase 4 items 1+2: stage time-costs written in words, the
    // Production number model ("4 pts" / "→ 7/10" / legend), and — item 4 follow-on —
    // the shop's plan-path effect copy pinned to SPEC-content-gear.md §2's grid so the
    // shop can never again describe the legacy ScoreAxis mapping (the "mic granting
    // Creativity" screenshot drift). New test FILE: zero edits to existing test files.
    public class CreationStageLabelsTests
    {
        // Item 2: "Start Production (3h)" — the plan's exact worked example.
        [TestCase(0, 1, 3, "Start Production (3h)")]
        [TestCase(1, 1, 3, "Start Polish (3h)")]
        [TestCase(1, 0, 3, "Start Polish")] // pc_t1 zeroes Polish — no "(0h)" suffix
        [TestCase(0, 2, 3, "Start Production (6h)")]
        public void CommitLabel_WordedActionPlusCost(int stageIndex, int ticks, int hoursPerTick, string expected)
        {
            Assert.AreEqual(expected, CreationStageLabels.CommitLabel(stageIndex, ticks, hoursPerTick));
        }

        [Test]
        public void CommitLabel_PolishStage_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CreationStageLabels.CommitLabel(2, 1, 3));
        }

        [TestCase(1, 3, "Picking a move finishes the edit (3h)")]
        [TestCase(0, 3, "Picking a move finishes the edit (no time)")]
        public void PolishCostCaption_WordedCost(int ticks, int hoursPerTick, string expected)
        {
            Assert.AreEqual(expected, CreationStageLabels.PolishCostCaption(ticks, hoursPerTick));
        }

        [TestCase(0, "0 pts")]
        [TestCase(1, "1 pt")]
        [TestCase(4, "4 pts")]
        public void PointsLabel_AllocatedPointsOnly(int points, string expected)
        {
            Assert.AreEqual(expected, CreationStageLabels.PointsLabel(points));
        }

        [Test]
        public void ProjectedScoreLabel_ArrowPrefix()
        {
            Assert.AreEqual("→ 7/10", CreationStageLabels.ProjectedScoreLabel(7));
        }

        [Test]
        public void PointsLegend_ExplainsTheRowNumberModel()
        {
            Assert.AreEqual("points → projected score", CreationStageLabels.PointsLegend);
        }

        // Phase 4 item 4 (Spec-F audit follow-on): the shop's plan-path effect copy for
        // all 8 gear items, derived from SPEC-content-gear.md §2's grid values exactly
        // (BonusPoints / CapBonus / BaselineBonus / StageTickReduction per line+tier).
        // Categories are spec-correct: mic → Production, ring light/phone → Visuals,
        // pc → Creativity + editing speed. Engagement/Freshness are never touched by
        // gear (spec §2/§5) and never appear in copy.
        [TestCase(0, 0, 1, 0, 0f, 0.5f, 0f, 0, "Visuals +0.5 (cap +1)")]                                          // ringlight_t1
        [TestCase(1, 0, 1, 0, 0f, 1.1f, 0f, 0, "+1 effort, Visuals +1.1 (cap +1)")]                               // ringlight_t2
        [TestCase(1, 0, 0, 1, 0f, 0f, 0.3f, 0, "+1 effort, Production +0.3 (cap +1)")]                            // mic_t1
        [TestCase(2, 0, 0, 2, 0f, 0f, 0.9f, 0, "+2 effort, Production +0.9 (cap +2)")]                            // mic_t2
        [TestCase(1, 0, 1, 0, 0f, 0.3f, 0f, 0, "+1 effort, Visuals +0.3 (cap +1)")]                               // phone_t1
        [TestCase(2, 0, 1, 0, 0f, 0.9f, 0.3f, 0, "+2 effort, Visuals +0.9 (cap +1), Production +0.3")]            // phone_t2
        [TestCase(1, 0, 0, 0, 0f, 0f, 0f, 1, "+1 effort, Polish costs no hours")]                                 // pc_t1
        [TestCase(2, 2, 0, 0, 0.7f, 0f, 0f, 2, "+2 effort, Creativity +0.7 (cap +2), Polish+Production cost no hours")] // pc_t2
        public void DescribeEffortEffect_AllEightGearItems_MatchSpecFGrid(
            int bonusPoints, int capC, int capV, int capP, float baseC, float baseV, float baseP, int reduction, string expected)
        {
            Assert.AreEqual(expected, ShopViewModel.DescribeEffortEffect(
                bonusPoints, capC, capV, capP, baseC, baseV, baseP, reduction));
        }
    }
}
