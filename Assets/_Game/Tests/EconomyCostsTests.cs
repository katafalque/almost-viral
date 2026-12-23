using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Economy;
using Game.Core.Scoring;
using Game.Data;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    // SPEC-economy-costs.md §10 (Spec A) -- all 18 tests.
    public class EconomyCostsTests
    {
        private static BudgetTierDef Scrappy() => new BudgetTierDef("budget_scrappy", 0, 0, 0, 0.0, 0.0, new[] { 1000 }, new[] { 0 });
        private static BudgetTierDef Standard() => new BudgetTierDef("budget_standard", 1, 25, 1, 0.3, 0.3, new[] { 250, 750 }, new[] { 15, 0 });
        private static BudgetTierDef Premium() => new BudgetTierDef("budget_premium", 2, 80, 3, 0.9, 0.9, new[] { 150, 350, 500 }, new[] { 120, 40, -10 });
        private static BudgetTierCatalog Tiers() => new BudgetTierCatalog(new[] { Scrappy(), Standard(), Premium() });

        private static Dictionary<string, TopicDef> Topics() => ContentDepthFixtures.TopicsById();
        private static FormatCatalog Formats() => ContentDepthFixtures.Catalog();

        private static OpportunityCardCatalog Cards() => new OpportunityCardCatalog(new[]
        {
            new OpportunityCardDef("card_ship_it", "Ship it as is.", "", 1.0f, OpportunityTrigger.Always, "", 0, 0, new[] { 0, 0, 0, 0, 0 }, 0, true),
        });

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 300,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        private static BalanceConfig Bal() => BalanceConfig.Default();

        private static SimulationFacade MakeFacade(GameState state, BudgetTierCatalog budgets)
        {
            return new SimulationFacade(state, Bal(), Profile(), Topics().Values,
                EconomyConfig.Default(), null, null, null, null, null, null,
                DayCycleConfig.Default(), Formats(), Cards(), CreationConfig.Default(), ScoringConfig.Default(),
                null, budgets);
        }

        // ---- Test 1 ----

        [Test]
        public void BudgetTier_CatalogRejectsNonZeroFreeTier()
        {
            var bad = new BudgetTierDef("bad", 0, 1, 0, 0, 0, new[] { 1000 }, new[] { 0 });
            Assert.Throws<InvalidOperationException>(() => new BudgetTierCatalog(new[] { bad }));

            Assert.DoesNotThrow(() => Tiers());
        }

        // ---- Test 2 ----

        [Test]
        public void BudgetTier_AssetsMatchSpec()
        {
            var scrappy = AssetDatabase.LoadAssetAtPath<BudgetTierSO>("Assets/_Game/Data/Budget/Budget_Scrappy.asset");
            var standard = AssetDatabase.LoadAssetAtPath<BudgetTierSO>("Assets/_Game/Data/Budget/Budget_Standard.asset");
            var premium = AssetDatabase.LoadAssetAtPath<BudgetTierSO>("Assets/_Game/Data/Budget/Budget_Premium.asset");
            Assert.IsNotNull(scrappy);
            Assert.IsNotNull(standard);
            Assert.IsNotNull(premium);

            void AssertTier(BudgetTierSO so, long cost, int points, float v, float p, int[] permille)
            {
                BudgetTierDef def = so.ToCore();
                Assert.AreEqual(cost, def.Cost, so.name);
                Assert.AreEqual(points, def.BonusPoints, so.name);
                Assert.AreEqual(v, def.VisualsBaselineBonus, 1e-6, so.name);
                Assert.AreEqual(p, def.ProductionBaselineBonus, 1e-6, so.name);
                int sum = 0;
                foreach (int x in permille) sum += x;
                Assert.AreEqual(1000, sum, so.name);
                CollectionAssert.AreEqual(permille, def.OutcomePermille, so.name);
            }

            AssertTier(scrappy, 0, 0, 0f, 0f, new[] { 1000 });
            AssertTier(standard, 25, 1, 0.3f, 0.3f, new[] { 250, 750 });
            AssertTier(premium, 80, 3, 0.9f, 0.9f, new[] { 150, 350, 500 });
        }

        // ---- Test 3 ----

        [Test]
        public void BudgetTier_NeverTouchesCFE()
        {
            foreach (BudgetTierDef tier in Tiers().All)
            {
                EffortModifiers m = tier.ToEffortModifiers();
                Assert.AreEqual(0.0, m.CategoryBaselineBonus[(int)ScoreCategory.Creativity], tier.Id);
                Assert.AreEqual(0.0, m.CategoryBaselineBonus[(int)ScoreCategory.Freshness], tier.Id);
                Assert.AreEqual(0.0, m.CategoryBaselineBonus[(int)ScoreCategory.Engagement], tier.Id);
                foreach (int c in m.CategoryCapBonus) Assert.AreEqual(0, c, tier.Id);
                Assert.AreEqual(0, m.StageTickReduction, tier.Id);
            }
        }

        // ---- Test 4 ----

        [Test]
        public void CreationCost_ExactRows()
        {
            var vlog = new FormatDef("vlog", FormatWeights.Balanced, new double[5], 0);
            var tutorial = new FormatDef("tutorial", FormatWeights.Balanced, new double[5], 18);
            var review = new FormatDef("review", FormatWeights.Balanced, new double[5], 14);

            Assert.AreEqual(0, CreationCost.For(vlog, Scrappy()));
            Assert.AreEqual(80, CreationCost.For(vlog, Premium()));
            Assert.AreEqual(18, CreationCost.For(tutorial, Scrappy()));
            Assert.AreEqual(98, CreationCost.For(tutorial, Premium()));
            Assert.AreEqual(39, CreationCost.For(review, Standard()));
        }

        // ---- Test 5 -- THE ANTI-SOFTLOCK PIN, NEVER DELETE ----

        [Test]
        public void CreationCost_CheapestTotalIsZero()
        {
            var formatCatalog = AssetDatabase.LoadAssetAtPath<FormatCatalogSO>("Assets/_Game/Data/FormatCatalog.asset");
            var scoringCfg = AssetDatabase.LoadAssetAtPath<ScoringConfigSO>("Assets/_Game/Data/ScoringConfig.asset");
            var budgetCatalog = AssetDatabase.LoadAssetAtPath<BudgetTierCatalogSO>("Assets/_Game/Data/Budget/BudgetTierCatalog.asset");
            Assert.IsNotNull(formatCatalog);
            Assert.IsNotNull(scoringCfg);
            Assert.IsNotNull(budgetCatalog);

            var formats = new FormatCatalog(formatCatalog.ToCore(scoringCfg.ToCore()));
            var tiers = new BudgetTierCatalog(budgetCatalog.ToCore());

            Assert.AreEqual(0, CreationCost.CheapestTotal(formats, tiers));
        }

        // ---- Test 6 ----

        [Test]
        public void EffortModifiers_Plus_SumsAndMaxes()
        {
            var a = new EffortModifiers(2, new[] { 1, 0, 0, 0, 0 }, new[] { 0.1, 0.0, 0.0, 0.0, 0.0 }, 1);
            var b = new EffortModifiers(3, new[] { 0, 0, 1, 0, 0 }, new[] { 0.0, 0.0, 0.2, 0.0, 0.0 }, 2);
            EffortModifiers sum = a.Plus(b);

            Assert.AreEqual(5, sum.BonusPoints);
            Assert.AreEqual(1, sum.CategoryCapBonus[0]);
            Assert.AreEqual(1, sum.CategoryCapBonus[2]);
            Assert.AreEqual(0.1, sum.CategoryBaselineBonus[0], 1e-9);
            Assert.AreEqual(0.2, sum.CategoryBaselineBonus[2], 1e-9);
            Assert.AreEqual(2, sum.StageTickReduction); // max(1,2) = 2

            var huge = new EffortModifiers(0, new int[5], new double[5], 5);
            Assert.AreEqual(2, a.Plus(huge).StageTickReduction, "clamped to CreationTicks.MaxReduction");
        }

        // ---- Test 7 ----

        [Test]
        public void EffortBudget_WithTier()
        {
            CreationConfig cfg = CreationConfig.Default();
            Assert.AreEqual(12, cfg.EffortBudget(0 + Scrappy().BonusPoints, 0));
            Assert.AreEqual(15, cfg.EffortBudget(0 + Premium().BonusPoints, 0));
            Assert.AreEqual(25, cfg.EffortBudget(7 + Premium().BonusPoints, 3));
        }

        // ---- Test 8 (extends SPEC-content-gear test 7) ----

        [Test]
        public void BudgetCapCoherence_WithTiers()
        {
            CreationConfig cfg = CreationConfig.Default();
            Game.Core.GearCatalog catalog = GearEffortTests.BuildEffortCatalog();
            BudgetTierDef[] tiers = { Scrappy(), Standard(), Premium() };

            int SumCaps(EffortModifiers m)
            {
                return cfg.CapFor(ScoreCategory.Creativity, m)
                     + cfg.CapFor(ScoreCategory.Visuals, m)
                     + cfg.CapFor(ScoreCategory.Production, m)
                     + cfg.CapFor(ScoreCategory.Engagement, m);
            }

            string[] lines = { "ringlight", "mic", "phone", "pc" };
            int combos = 0;
            for (int r = 0; r <= 2; r++)
            for (int m = 0; m <= 2; m++)
            for (int p = 0; p <= 2; p++)
            for (int c = 0; c <= 2; c++)
            {
                var owned = new List<string>();
                int[] tierCounts = { r, m, p, c };
                for (int lineIdx = 0; lineIdx < lines.Length; lineIdx++)
                {
                    for (int t = 1; t <= tierCounts[lineIdx]; t++) owned.Add($"{lines[lineIdx]}_t{t}");
                }

                EffortModifiers gearMods = Game.Core.GearEffects.AggregateEffort(owned, catalog);
                int capSum = SumCaps(gearMods); // budget contributes 0 caps, unaffected

                for (int masteryTier = 0; masteryTier <= 3; masteryTier++)
                {
                    foreach (BudgetTierDef tier in tiers)
                    {
                        int budget = cfg.EffortBudget(gearMods.BonusPoints + tier.BonusPoints, masteryTier);
                        Assert.GreaterOrEqual(capSum, budget,
                            $"combo r{r}m{m}p{p}c{c} mastery{masteryTier} tier{tier.Id}: caps {capSum} < budget {budget}");
                    }
                }
                combos++;
            }
            Assert.AreEqual(81, combos);
        }

        // ---- Tests 9 / 10: the score ladders (pinned allocations, never a search) ----

        private static int ScoreFor(FormatDef format, TopicDef topic, int[] points, BudgetTierDef tier, out int sumPermille)
        {
            var ctx = new CreationContext(topic, format, 0, tier.ToEffortModifiers(), 0, 1);
            var plan = new CreationPlan(topic.Id, format.Id, "", points, tier.Id);
            ScoreSet s = CreationScoring.Evaluate(plan, new GameState(), ctx, CreationConfig.Default(), Bal(), null, new[] { 0.5, 0.5, 0.5, 0.5 });
            sumPermille = ScoreWeighting.WeightedSumPermille(s, format.Weights);
            return ScoreWeighting.ScoreSum(s, format.Weights);
        }

        [Test]
        public void Scores_VlogLadder_BothAllocations()
        {
            FormatDef vlog = ContentDepthFixtures.Vlog();
            TopicDef cooking = ContentDepthFixtures.Cooking(); // Strong affinity with vlog (1150)

            // intuitive
            int sScrappy = ScoreFor(vlog, cooking, new[] { 6, 0, 0, 0, 6 }, Scrappy(), out int pScrappy);
            int sStandard = ScoreFor(vlog, cooking, new[] { 6, 0, 1, 0, 6 }, Standard(), out int pStandard);
            int sPremium = ScoreFor(vlog, cooking, new[] { 6, 0, 3, 0, 6 }, Premium(), out int pPremium);

            Assert.AreEqual(7050, pScrappy);
            Assert.AreEqual(7400, pStandard);
            Assert.AreEqual(8200, pPremium);
            Assert.AreEqual(21, sScrappy);
            Assert.AreEqual(22, sStandard);
            Assert.AreEqual(25, sPremium);
            AssertM(1.082, sScrappy);
            AssertM(1.168, sStandard);
            AssertM(1.450, sPremium);

            // optimal
            int sOptScrappy = ScoreFor(vlog, cooking, new[] { 3, 0, 3, 0, 6 }, Scrappy(), out int pOptScrappy);
            int sOptStandard = ScoreFor(vlog, cooking, new[] { 4, 0, 2, 1, 6 }, Standard(), out int pOptStandard);
            int sOptPremium = ScoreFor(vlog, cooking, new[] { 6, 0, 3, 0, 6 }, Premium(), out int pOptPremium);

            Assert.AreEqual(7325, pOptScrappy);
            Assert.AreEqual(7550, pOptStandard);
            Assert.AreEqual(8200, pOptPremium);
            Assert.AreEqual(22, sOptScrappy);
            Assert.AreEqual(23, sOptStandard);
            Assert.AreEqual(25, sOptPremium);
            AssertM(1.168, sOptScrappy);
            AssertM(1.258, sOptStandard);
            AssertM(1.450, sOptPremium);

            // documented tie at Standard optimal
            ScoreFor(vlog, cooking, new[] { 5, 0, 2, 0, 6 }, Standard(), out int pTie);
            Assert.AreEqual(7550, pTie);
        }

        [Test]
        public void Scores_TutorialLadder_BothAllocations()
        {
            FormatDef tutorial = ContentDepthFixtures.Tutorial();
            TopicDef cooking = ContentDepthFixtures.Cooking(); // Strong affinity with tutorial (1150)

            // intuitive
            int sScrappy = ScoreFor(tutorial, cooking, new[] { 0, 0, 6, 6, 0 }, Scrappy(), out int pScrappy);
            int sStandard = ScoreFor(tutorial, cooking, new[] { 1, 0, 6, 6, 0 }, Standard(), out int pStandard);
            int sPremium = ScoreFor(tutorial, cooking, new[] { 3, 0, 6, 6, 0 }, Premium(), out int pPremium);

            Assert.AreEqual(7050, pScrappy);
            Assert.AreEqual(7300, pStandard);
            Assert.AreEqual(7975, pPremium);
            Assert.AreEqual(21, sScrappy);
            Assert.AreEqual(22, sStandard);
            Assert.AreEqual(24, sPremium);

            // optimal
            int sOptScrappy = ScoreFor(tutorial, cooking, new[] { 1, 0, 3, 6, 2 }, Scrappy(), out int pOptScrappy);
            int sOptStandard = ScoreFor(tutorial, cooking, new[] { 3, 0, 3, 5, 2 }, Standard(), out int pOptStandard);
            int sOptPremium = ScoreFor(tutorial, cooking, new[] { 3, 0, 4, 6, 2 }, Premium(), out int pOptPremium);

            Assert.AreEqual(7225, pOptScrappy);
            Assert.AreEqual(7600, pOptStandard);
            Assert.AreEqual(8250, pOptPremium);
            Assert.AreEqual(22, sOptScrappy);
            Assert.AreEqual(23, sOptStandard);
            Assert.AreEqual(25, sOptPremium);

            // cross-format identity under optimal play: S(Premium) - S(Scrappy) == 3 on
            // BOTH formats (this pins the corrected §6.1b claim -- an old +4/+3
            // asymmetry must fail this test).
            Assert.AreEqual(3, sOptPremium - sOptScrappy);
        }

        private static void AssertM(double expected, int scoreSum)
        {
            double m = LikeCurve.QualityMultiplier(scoreSum, Bal());
            Assert.AreEqual(expected, m, 1e-9);
        }

        // ---- Test 11 ----

        [Test]
        public void BudgetOutcome_SelectBoundaries()
        {
            BudgetTierDef premium = Premium();
            Assert.AreEqual(0, BudgetOutcome.Select(0.0, premium));
            Assert.AreEqual(0, BudgetOutcome.Select(0.1499, premium));
            Assert.AreEqual(1, BudgetOutcome.Select(0.15, premium));
            Assert.AreEqual(1, BudgetOutcome.Select(0.4999, premium));
            Assert.AreEqual(2, BudgetOutcome.Select(0.5, premium));
            Assert.AreEqual(2, BudgetOutcome.Select(0.999999, premium));

            BudgetTierDef standard = Standard();
            Assert.AreEqual(0, BudgetOutcome.Select(0.2499, standard));
            Assert.AreEqual(1, BudgetOutcome.Select(0.25, standard));

            BudgetTierDef scrappy = Scrappy();
            Assert.AreEqual(0, BudgetOutcome.Select(0.0, scrappy));
            Assert.AreEqual(0, BudgetOutcome.Select(0.999999, scrappy));
        }

        // ---- Test 12 ----

        [Test]
        public void BudgetOutcome_ExpectedReachExact()
        {
            double ExpectedReach(BudgetTierDef tier)
            {
                double sum = 0;
                for (int i = 0; i < tier.OutcomePermille.Length; i++)
                {
                    sum += tier.OutcomePermille[i] / 1000.0 * (1.0 + tier.OutcomeReachPercent[i] / 100.0);
                }
                return sum;
            }

            Assert.AreEqual(1.000, ExpectedReach(Scrappy()), 1e-9);
            Assert.AreEqual(1.0375, ExpectedReach(Standard()), 1e-9);
            Assert.AreEqual(1.270, ExpectedReach(Premium()), 1e-9);
        }

        // ---- Test 13 ----

        [Test]
        public void BudgetStream_IsDisjointAndAlwaysDrawn()
        {
            const int seed = 4242;
            var postSeeds = new HashSet<ulong>();
            var craftSeeds = new HashSet<ulong>();
            var cardSeeds = new HashSet<ulong>();
            var hypeSeeds = new HashSet<ulong>();
            for (int i = 0; i < 1000; i++)
            {
                postSeeds.Add(CreationRng.PostSeed(seed, i));
                craftSeeds.Add(CreationRng.CraftSeed(seed, i));
                cardSeeds.Add(CreationRng.CardSeed(seed, i));
                hypeSeeds.Add(Game.Core.Mastery.HypeRng.Seed(seed, i));
            }

            for (int i = 0; i < 1000; i++)
            {
                ulong budgetSeed = BudgetRng.Seed(seed, i);
                Assert.IsFalse(postSeeds.Contains(budgetSeed), $"budgetSeed({i}) aliases a postSeed");
                Assert.IsFalse(craftSeeds.Contains(budgetSeed), $"budgetSeed({i}) aliases a craftSeed");
                Assert.IsFalse(cardSeeds.Contains(budgetSeed), $"budgetSeed({i}) aliases a cardSeed");
                Assert.IsFalse(hypeSeeds.Contains(budgetSeed), $"budgetSeed({i}) aliases a hypeSeed");
            }

            // Publishing at the same postIndex with Scrappy vs Premium leaves RngFactor bit-identical.
            ContentPiece PublishAt(string tierId)
            {
                var state = new GameState { Seed = 999, Followers = 500, Cash = 1000 };
                SimulationFacade facade = MakeFacade(state, Tiers());
                CreationSession session = facade.BeginCreation();
                session.TrySetConcept("cooking", "vlog");
                facade.CommitCreationStage();
                session.TrySetBudgetTier(tierId);
                facade.CommitCreationStage();
                session.TryChooseCard(session.Options.Count - 1);
                facade.CommitCreationStage();
                PublishAttempt attempt = facade.TryPublishPost(session.ToPlan());
                Assert.IsTrue(attempt.Success);
                return attempt.Piece;
            }

            ContentPiece scrappyPiece = PublishAt("budget_scrappy");
            ContentPiece premiumPiece = PublishAt("budget_premium");
            Assert.AreEqual(scrappyPiece.RngFactor, premiumPiece.RngFactor);
        }

        // ---- Test 14 -- the C15/F12 companion, NEVER DELETE ----

        [Test]
        public void LegacyPath_BitIdenticalWithBudgetStream()
        {
            var stateNoBudgets = new GameState { Seed = 777, Followers = 300 };
            var facadeNoBudgets = new SimulationFacade(stateNoBudgets, Bal(), Profile(), Topics().Values);
            ContentPiece legacyPiece = facadeNoBudgets.PublishPost("gaming");

            var stateWithBudgets = new GameState { Seed = 777, Followers = 300 };
            SimulationFacade facadeWithBudgets = MakeFacade(stateWithBudgets, Tiers());
            ContentPiece budgetPiece = facadeWithBudgets.PublishPost("gaming");

            Assert.AreEqual(legacyPiece.Creativity, budgetPiece.Creativity);
            Assert.AreEqual(legacyPiece.Freshness, budgetPiece.Freshness);
            Assert.AreEqual(legacyPiece.Visuals, budgetPiece.Visuals);
            Assert.AreEqual(legacyPiece.ScoreSum, budgetPiece.ScoreSum);
            Assert.AreEqual(legacyPiece.RngFactor, budgetPiece.RngFactor);
            Assert.AreEqual(legacyPiece.BoostBonusPercent, budgetPiece.BoostBonusPercent);
            Assert.AreEqual(legacyPiece.TotalLikesTarget, budgetPiece.TotalLikesTarget);
        }

        // ---- Test 15 ----

        [Test]
        public void Publish_ChargesExactlyOnce_EventOrderPinned()
        {
            var state = new GameState { Seed = 1, Followers = 300, Cash = 200 };
            SimulationFacade facade = MakeFacade(state, Tiers());

            var events = new List<string>();
            facade.CashChanged += (newTotal, delta) => events.Add($"cash:{newTotal}:{delta}");
            facade.PostPublished += _ => events.Add("published");

            CreationSession session = facade.BeginCreation();
            session.TrySetConcept("cooking", "vlog");
            facade.CommitCreationStage();
            Assert.IsTrue(session.TrySetBudgetTier("budget_premium"));
            facade.CommitCreationStage();
            session.TryChooseCard(session.Options.Count - 1);
            facade.CommitCreationStage();

            PublishAttempt attempt = facade.TryPublishPost(session.ToPlan());
            Assert.IsTrue(attempt.Success);
            Assert.AreEqual(120, state.Cash);

            int cashIdx = events.IndexOf("cash:120:-80");
            int pubIdx = events.IndexOf("published");
            Assert.AreNotEqual(-1, cashIdx, string.Join(",", events));
            Assert.AreNotEqual(-1, pubIdx, string.Join(",", events));
            Assert.Less(cashIdx, pubIdx);
            Assert.AreEqual(1, events.FindAll(e => e.StartsWith("cash:")).Count);
        }

        // ---- Test 16 ----
        // The selection-time gate (§3 guard 1) refuses Premium at cash 79 before a
        // session ever reaches Production, so this drives TryPublishPost(CreationPlan)
        // directly with a hand-built plan -- proving the publish-time safety net (guard
        // 2) exists as defense in depth, independent of the UI ever letting this happen.

        [Test]
        public void Publish_InsufficientFunds_ChangesNothing()
        {
            var state = new GameState { Seed = 1, Followers = 300, Cash = 79 };
            SimulationFacade facade = MakeFacade(state, Tiers());

            bool anyCashEvent = false;
            bool anyPublishEvent = false;
            facade.CashChanged += (_, __) => anyCashEvent = true;
            facade.PostPublished += _ => anyPublishEvent = true;

            var recentTopicsBefore = new List<string>(state.RecentTopicIds);
            var recentCardsBefore = new List<string>(state.RecentCardIds);
            int nextPostIndexBefore = state.NextPostIndex;
            int postsCountBefore = state.Posts.Count;

            var plan = new CreationPlan("cooking", "vlog", "", new[] { 0, 0, 0, 0, 0 }, "budget_premium");
            PublishAttempt attempt = facade.TryPublishPost(plan);

            Assert.IsFalse(attempt.Success);
            Assert.AreEqual(PublishBlockReason.InsufficientFunds, attempt.Reason);
            Assert.AreEqual(1, attempt.Shortfall);
            Assert.AreEqual(79, state.Cash);
            Assert.AreEqual(nextPostIndexBefore, state.NextPostIndex);
            Assert.AreEqual(postsCountBefore, state.Posts.Count);
            CollectionAssert.AreEqual(recentTopicsBefore, state.RecentTopicIds);
            CollectionAssert.AreEqual(recentCardsBefore, state.RecentCardIds);
            Assert.IsFalse(anyCashEvent);
            Assert.IsFalse(anyPublishEvent);
        }

        // ---- Test 17 -- the plan's Phase-5 acceptance test, written now ----

        [Test]
        public void Softlock_FreePathAtZeroCashWithBillOverdue()
        {
            var state = new GameState { Seed = 1, Followers = 300, Cash = 0, BillArrears = 40 };
            SimulationFacade facade = MakeFacade(state, Tiers());

            CreationSession session = facade.BeginCreation();
            Assert.IsTrue(session.TrySetConcept("cooking", "vlog"));
            facade.CommitCreationStage();
            Assert.IsTrue(session.TrySetBudgetTier("budget_scrappy"));
            Assert.AreEqual(0, session.CurrentCost);
            facade.CommitCreationStage();
            session.TryChooseCard(session.Options.Count - 1);
            facade.CommitCreationStage();

            PublishAttempt attempt = facade.TryPublishPost(session.ToPlan());
            Assert.IsTrue(attempt.Success);
            Assert.AreEqual(0, state.Cash);
            Assert.Greater(attempt.Piece.TotalLikesTarget, 0);
        }

        // ---- Test 18 ----

        [Test]
        public void BudgetDowngrade_TrimsHighestFirst()
        {
            var state = new GameState { Seed = 1, Followers = 300, Cash = 1000 };
            SimulationFacade facade = MakeFacade(state, Tiers());

            CreationSession session = facade.BeginCreation();
            session.TrySetConcept("cooking", "vlog");
            facade.CommitCreationStage();

            Assert.IsTrue(session.TrySetBudgetTier("budget_premium"));
            Assert.AreEqual(15, session.EffortBudget);

            Assert.IsTrue(session.TryAllocate(ScoreCategory.Creativity, 6));
            Assert.IsTrue(session.TryAllocate(ScoreCategory.Visuals, 3));
            Assert.IsTrue(session.TryAllocate(ScoreCategory.Engagement, 6));
            Assert.AreEqual(15, session.EffortSpent);

            int scoresChangedCount = 0;
            session.ScoresChanged += () => scoresChangedCount++;

            Assert.IsTrue(session.TrySetBudgetTier("budget_scrappy"));
            Assert.AreEqual(12, session.EffortBudget);
            Assert.AreEqual(12, session.EffortSpent);
            Assert.AreEqual(4, session.PointsIn(ScoreCategory.Creativity));
            Assert.AreEqual(3, session.PointsIn(ScoreCategory.Visuals));
            Assert.AreEqual(0, session.PointsIn(ScoreCategory.Production));
            Assert.AreEqual(5, session.PointsIn(ScoreCategory.Engagement));
            Assert.AreEqual(1, scoresChangedCount);
        }
    }
}
