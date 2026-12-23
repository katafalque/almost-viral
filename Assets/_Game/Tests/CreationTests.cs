using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Scoring;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-content-creation.md §12 (tests 1, 2 skipped implementation-detail duplicates
    // -- see below; 3-5, 7-24; test 6 is DataValidationTests.TopicAffinity_AuthoringRules).
    public class CreationTests
    {
        private static CreationConfig Cfg() => CreationConfig.Default();

        private static Dictionary<string, TopicDef> Topics() => ContentDepthFixtures.TopicsById();

        private static FormatCatalog Formats() => ContentDepthFixtures.Catalog();

        private static OpportunityCardCatalog Cards()
        {
            return new OpportunityCardCatalog(new[]
            {
                new OpportunityCardDef("card_trending_sound", "A trending sound just blew up. Use it?", "",
                    1.0f, OpportunityTrigger.Always, "", 0, 0, new[] { -1, 0, 0, 0, 2 }, 0, false),
                new OpportunityCardDef("card_reshoot", "Reshoot the messy take.", "",
                    1.0f, OpportunityTrigger.Always, "", 0, 0, new[] { 0, 0, 1, 1, -1 }, 0, false),
                new OpportunityCardDef("card_clickbait_thumb", "Slap a clickbait thumbnail on it.", "",
                    0.8f, OpportunityTrigger.Always, "", 0, 0, new[] { -2, 0, 0, 0, 1 }, 20, false),
                new OpportunityCardDef("card_pin_comment", "Pin a comment that starts an argument.", "",
                    0.7f, OpportunityTrigger.Always, "", 0, 0, new[] { 0, 0, -1, -1, 2 }, 0, false),
                new OpportunityCardDef("card_ship_it", "Ship it as is.", "",
                    1.0f, OpportunityTrigger.Always, "", 0, 0, new[] { 0, 0, 0, 0, 0 }, 0, true),
            });
        }

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 300,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        private static BalanceConfig Bal() => BalanceConfig.Default();

        private static SimulationFacade MakeFacade(GameState state, bool withCreation = true, DayCycleConfig dayCycle = null)
        {
            if (!withCreation)
            {
                return new SimulationFacade(state, Bal(), Profile(), Topics().Values);
            }
            return new SimulationFacade(state, Bal(), Profile(), Topics().Values,
                EconomyConfig.Default(), null, null, null, null, null, null,
                dayCycle ?? DayCycleConfig.Default(), Formats(), Cards(), Cfg(), ScoringConfig.Default());
        }

        // ---- CreationConfig / EffortModifiers / affinity (tests 1-5, 24) ----

        [Test]
        public void EffortYield_TableIsValid()
        {
            CreationConfig cfg = Cfg();
            Assert.AreEqual(9, cfg.EffortYield.Length);
            Assert.AreEqual(0.0, cfg.EffortYield[0]);
            for (int i = 1; i < cfg.EffortYield.Length; i++)
            {
                Assert.GreaterOrEqual(cfg.EffortYield[i], cfg.EffortYield[i - 1], $"index {i}");
            }

            // index > 8 clamps to the last entry (7.2): an 8-point and a 20-point
            // allocation must produce the identical raw category score.
            var ctx = new CreationContext(ContentDepthFixtures.Cooking(), ContentDepthFixtures.Story(), 0, EffortModifiers.None, 0, 1);
            double[] jitter = { 0.5, 0.5, 0.5, 0.5 };

            var plan8 = new CreationPlan("cooking", "story", "", new[] { 8, 0, 0, 0, 0 });
            var plan20 = new CreationPlan("cooking", "story", "", new[] { 20, 0, 0, 0, 0 });

            var state = new GameState();
            ScoreSet s8 = CreationScoring.Evaluate(plan8, state, ctx, cfg, Bal(), null, jitter);
            ScoreSet s20 = CreationScoring.Evaluate(plan20, state, ctx, cfg, Bal(), null, jitter);
            Assert.AreEqual(s8.Creativity, s20.Creativity);
        }

        [Test]
        public void EffortBudget_Exact()
        {
            CreationConfig cfg = Cfg();
            Assert.AreEqual(12, cfg.EffortBudget(0, 0));
            Assert.AreEqual(17, cfg.EffortBudget(3, 2));
            Assert.AreEqual(21, cfg.EffortBudget(6, 3));
        }

        [Test]
        public void CapFor_Exact()
        {
            CreationConfig cfg = Cfg();
            Assert.AreEqual(6, cfg.CapFor(ScoreCategory.Creativity, EffortModifiers.None));
            Assert.AreEqual(0, cfg.CapFor(ScoreCategory.Freshness, EffortModifiers.None));
            Assert.AreEqual(6, cfg.CapFor(ScoreCategory.Visuals, EffortModifiers.None));
            Assert.AreEqual(6, cfg.CapFor(ScoreCategory.Production, EffortModifiers.None));
            Assert.AreEqual(6, cfg.CapFor(ScoreCategory.Engagement, EffortModifiers.None));

            var geared = new EffortModifiers(0, new[] { 0, 0, 2, 1, 0 }, new double[5], 0);
            Assert.AreEqual(6, cfg.CapFor(ScoreCategory.Creativity, geared));
            Assert.AreEqual(0, cfg.CapFor(ScoreCategory.Freshness, geared));
            Assert.AreEqual(8, cfg.CapFor(ScoreCategory.Visuals, geared));
            Assert.AreEqual(7, cfg.CapFor(ScoreCategory.Production, geared));
            Assert.AreEqual(6, cfg.CapFor(ScoreCategory.Engagement, geared));
        }

        [Test]
        public void TryAllocate_Rejections()
        {
            var state = new GameState();
            var session = new CreationSession(state, Cfg(), Formats(), Cards(), null, EffortModifiers.None,
                Bal(), Topics(), _ => false, 0, 1);
            session.TrySetConcept("cooking", "tutorial");
            session.Commit(); // Concept -> Production

            bool fired = false;
            session.ScoresChanged += () => fired = true;

            Assert.IsFalse(session.TryAllocate(ScoreCategory.Freshness, 1));
            Assert.IsFalse(fired);

            Assert.IsFalse(session.TryAllocate(ScoreCategory.Creativity, 7)); // over cap (6)
            Assert.IsFalse(fired);

            Assert.IsTrue(session.TryAllocate(ScoreCategory.Creativity, 6));
            Assert.IsTrue(session.TryAllocate(ScoreCategory.Visuals, 6)); // spent 12 == budget
            fired = false;
            Assert.IsFalse(session.TryAllocate(ScoreCategory.Production, 1)); // over budget, within cap
            Assert.IsFalse(fired);
        }

        [Test]
        public void Affinity_Exact()
        {
            CreationConfig cfg = Cfg();
            Assert.AreEqual(1150, TopicFormatAffinity.AffinityPermille(ContentDepthFixtures.Cooking(), "tutorial", cfg));
            Assert.AreEqual(850, TopicFormatAffinity.AffinityPermille(ContentDepthFixtures.Comedy(), "review", cfg));
            Assert.AreEqual(1000, TopicFormatAffinity.AffinityPermille(ContentDepthFixtures.Cooking(), "story", cfg));
            Assert.AreEqual(1000, TopicFormatAffinity.AffinityPermille(ContentDepthFixtures.Cooking(), "unknown_format", cfg));
        }

        // SPEC-content-gear.md §9 test 7 (supersedes the Spec C test 24 placeholder
        // maxed figure "29 >= 21" -- the correct maxed figures are 30 >= 22, per Spec F
        // §3/§10 FLAG F6). Stock/mid/maxed per §3's table, plus an exhaustive sweep of
        // all 81 line/tier combinations x mastery tiers 0-3.
        [Test]
        public void BudgetCapCoherence_AllKits()
        {
            CreationConfig cfg = Cfg();
            GearCatalog catalog = GearEffortTests.BuildEffortCatalog();

            int SumCaps(EffortModifiers m)
            {
                return cfg.CapFor(ScoreCategory.Creativity, m)
                     + cfg.CapFor(ScoreCategory.Visuals, m)
                     + cfg.CapFor(ScoreCategory.Production, m)
                     + cfg.CapFor(ScoreCategory.Engagement, m);
            }

            EffortModifiers stock = GearEffects.AggregateEffort(new string[0], catalog);
            EffortModifiers mid = GearEffects.AggregateEffort(new[] { "ringlight_t1", "mic_t1", "phone_t1", "pc_t1" }, catalog);
            EffortModifiers maxed = GearEffects.AggregateEffort(new[] { "ringlight_t2", "mic_t2", "phone_t2", "pc_t2" }, catalog);

            Assert.AreEqual(24, SumCaps(stock));
            Assert.AreEqual(27, SumCaps(mid));
            Assert.AreEqual(30, SumCaps(maxed));

            Assert.GreaterOrEqual(SumCaps(stock), cfg.EffortBudget(stock.BonusPoints, 0));
            Assert.GreaterOrEqual(SumCaps(mid), cfg.EffortBudget(mid.BonusPoints, 1));
            Assert.GreaterOrEqual(SumCaps(maxed), cfg.EffortBudget(maxed.BonusPoints, 3));

            string[] lines = { "ringlight", "mic", "phone", "pc" };
            int combos = 0;
            for (int r = 0; r <= 2; r++)
            for (int m = 0; m <= 2; m++)
            for (int p = 0; p <= 2; p++)
            for (int c = 0; c <= 2; c++)
            {
                var owned = new List<string>();
                int[] tiers = { r, m, p, c };
                for (int lineIdx = 0; lineIdx < lines.Length; lineIdx++)
                {
                    for (int t = 1; t <= tiers[lineIdx]; t++) owned.Add($"{lines[lineIdx]}_t{t}");
                }

                EffortModifiers mods = GearEffects.AggregateEffort(owned, catalog);
                int capSum = SumCaps(mods);
                for (int masteryTier = 0; masteryTier <= 3; masteryTier++)
                {
                    int budget = cfg.EffortBudget(mods.BonusPoints, masteryTier);
                    Assert.GreaterOrEqual(capSum, budget,
                        $"combo r{r}m{m}p{p}c{c} mastery{masteryTier}: caps {capSum} < budget {budget}");
                }
                combos++;
            }
            Assert.AreEqual(81, combos);
        }

        // ---- CreationScoring.Evaluate (tests 7-9, 10, 13) ----

        [Test]
        public void CategoryScore_ExactRows()
        {
            // Creation 1: cooking+tutorial, stock, tier0, u=0.5 all, P6 V3 E3 C0.
            var ctx1 = new CreationContext(ContentDepthFixtures.Cooking(), ContentDepthFixtures.Tutorial(), 0, EffortModifiers.None, 0, 1);
            var plan1 = new CreationPlan("cooking", "tutorial", "", new[] { 0, 0, 3, 6, 3 });
            double[] jitterHalf = { 0.5, 0.5, 0.5, 0.5 };
            ScoreSet r1 = CreationScoring.Evaluate(plan1, new GameState(), ctx1, Cfg(), Bal(), null, jitterHalf);
            Assert.AreEqual(1, r1.Creativity);
            Assert.AreEqual(6, r1.Visuals);
            Assert.AreEqual(9, r1.Production);
            Assert.AreEqual(5, r1.Engagement);

            // Creation 2: identical stats, allocation dumped into weak categories: C6 E6 V0 P0.
            var plan2 = new CreationPlan("cooking", "tutorial", "", new[] { 6, 0, 0, 0, 6 });
            ScoreSet r2 = CreationScoring.Evaluate(plan2, new GameState(), ctx1, Cfg(), Bal(), null, jitterHalf);
            Assert.AreEqual(9, r2.Creativity);
            Assert.AreEqual(1, r2.Visuals);
            Assert.AreEqual(2, r2.Production); // RoundHalfAway(1.5) == 2
            Assert.AreEqual(8, r2.Engagement);

            // Creation 3: comedy+challenge, gear+mastery tier2, jitter {0.9,0.2,0.5,0.7}, E6 V6 C4 P1.
            var gear3 = new EffortModifiers(3, new[] { 0, 0, 2, 1, 0 }, new[] { 0.0, 0.0, 0.8, 0.3, 0.0 }, 0);
            var ctx3 = new CreationContext(ContentDepthFixtures.Comedy(), ContentDepthFixtures.Challenge(), 2, gear3, 0, 1);
            var plan3 = new CreationPlan("comedy", "challenge", "", new[] { 4, 0, 6, 1, 6 });
            double[] jitter3 = { 0.9, 0.2, 0.5, 0.7 };
            ScoreSet r3 = CreationScoring.Evaluate(plan3, new GameState(), ctx3, Cfg(), Bal(), null, jitter3);
            Assert.AreEqual(8, r3.Creativity);
            Assert.AreEqual(9, r3.Visuals);
            Assert.AreEqual(3, r3.Production);
            Assert.AreEqual(10, r3.Engagement); // 9.99 -> 10

            // Creation 4: same player, review (weak), burnout day, jitter all 0.5, C6 P6 V3 E2.
            var ctx4 = new CreationContext(ContentDepthFixtures.Comedy(), ContentDepthFixtures.Review(), 2, gear3, 0, 1);
            var plan4 = new CreationPlan("comedy", "review", "", new[] { 6, 0, 3, 6, 2 });
            ScoreSet r4 = CreationScoring.Evaluate(plan4, new GameState(), ctx4, Cfg(), Bal(), null, jitterHalf);
            Assert.AreEqual(7, r4.Creativity);
            Assert.AreEqual(6, r4.Visuals);
            Assert.AreEqual(8, r4.Production);
            Assert.AreEqual(4, r4.Engagement);
        }

        [Test]
        public void ScoreSet_ExactForFourCreations()
        {
            (ScoreSet result, OpportunityCardDef card) = FullCreation1();
            Assert.AreEqual(new ScoreSet(1, 10, 6, 9, 5), Apply(result, card));

            (ScoreSet r2, OpportunityCardDef c2) = FullCreation2();
            Assert.AreEqual(new ScoreSet(9, 10, 1, 2, 8), Apply(r2, c2));

            (ScoreSet r3, OpportunityCardDef c3) = FullCreation3();
            Assert.AreEqual(new ScoreSet(7, 7, 9, 3, 10), Apply(r3, c3));

            (ScoreSet r4, OpportunityCardDef c4) = FullCreation4();
            Assert.AreEqual(new ScoreSet(5, 6, 6, 8, 5), Apply(r4, c4));
        }

        [Test]
        public void ScoreSum_ExactForFourCreations()
        {
            (ScoreSet r1, OpportunityCardDef c1) = FullCreation1();
            Assert.AreEqual(21, ScoreWeighting.ScoreSum(Apply(r1, c1), ContentDepthFixtures.Tutorial().Weights));

            (ScoreSet r2, OpportunityCardDef c2) = FullCreation2();
            Assert.AreEqual(17, ScoreWeighting.ScoreSum(Apply(r2, c2), ContentDepthFixtures.Tutorial().Weights));

            (ScoreSet r3, OpportunityCardDef c3) = FullCreation3();
            Assert.AreEqual(24, ScoreWeighting.ScoreSum(Apply(r3, c3), ContentDepthFixtures.Challenge().Weights));

            (ScoreSet r4, OpportunityCardDef c4) = FullCreation4();
            Assert.AreEqual(18, ScoreWeighting.ScoreSum(Apply(r4, c4), ContentDepthFixtures.Review().Weights));
        }

        // The R3 acceptance test -- never delete.
        [Test]
        public void SkillExpression_GoodAllocationBeatsBad()
        {
            BalanceConfig bal = Bal();
            double r = LikeCurve.Reach(300, 1.0f, bal);

            (ScoreSet good, OpportunityCardDef cGood) = FullCreation1();
            int sGood = ScoreWeighting.ScoreSum(Apply(good, cGood), ContentDepthFixtures.Tutorial().Weights);
            double mGood = LikeCurve.QualityMultiplier(sGood, bal);
            int likesGood = LikeCurve.ComputeTotal(mGood, r, 1.0);

            (ScoreSet bad, OpportunityCardDef cBad) = FullCreation2();
            int sBad = ScoreWeighting.ScoreSum(Apply(bad, cBad), ContentDepthFixtures.Tutorial().Weights);
            double mBad = LikeCurve.QualityMultiplier(sBad, bal);
            int likesBad = LikeCurve.ComputeTotal(mBad, r, 1.0);

            Assert.AreEqual(21, sGood);
            Assert.AreEqual(17, sBad);
            Assert.AreEqual(1.082, mGood, 1e-9);
            Assert.AreEqual(0.778, mBad, 1e-9);
            Assert.AreEqual(585, likesGood);
            Assert.AreEqual(421, likesBad);
            Assert.GreaterOrEqual((double)likesGood / likesBad, 1.30);
        }

        [Test]
        public void Creation3_FullPipeline()
        {
            BalanceConfig bal = Bal();
            (ScoreSet raw, OpportunityCardDef card) = FullCreation3();
            ScoreSet final = Apply(raw, card);
            Assert.AreEqual(new ScoreSet(7, 7, 9, 3, 10), final);

            int s = ScoreWeighting.ScoreSum(final, ContentDepthFixtures.Challenge().Weights);
            Assert.AreEqual(24, s);
            double m = LikeCurve.QualityMultiplier(s, bal);
            Assert.AreEqual(1.352, m, 1e-9);

            // LikeCurve.Reach takes audienceScale as float (matching TopicDef's field
            // type); 1.05f has no exact binary representation, so the spec's own
            // double-precision worked value is reproduced only to float precision here.
            double rr = LikeCurve.Reach(300, 1.05f, bal);
            Assert.AreEqual(562.1037365484107, rr, 1e-4);
            double x = LikeCurve.RngFactor(0.5, bal);
            double trend = 1.45;

            int total = LikeCurve.ComputeTotal(m, rr, x, trend);
            int baseline = LikeCurve.ComputeTotal(m, rr, x, 1.0);
            int trendBonus = total - baseline;

            Assert.AreEqual(1102, total);
            Assert.AreEqual(342, trendBonus);
        }

        [Test]
        public void Creation4_BurnoutCardAndAffinity()
        {
            BalanceConfig bal = Bal();
            (ScoreSet raw, OpportunityCardDef card) = FullCreation4();
            ScoreSet final = Apply(raw, card);
            Assert.AreEqual(new ScoreSet(5, 6, 6, 8, 5), final);

            int sRaw = ScoreWeighting.ScoreSum(final, ContentDepthFixtures.Review().Weights);
            Assert.AreEqual(18, sRaw);

            int sEff = PacingService.ApplyBurnout(sRaw, 650, 5);
            Assert.AreEqual(12, sEff);
            double m = LikeCurve.QualityMultiplier(sEff, bal);
            Assert.AreEqual(0.488, m, 1e-9);

            double rr = LikeCurve.Reach(300, 1.05f, bal);
            double x = LikeCurve.RngFactor(0.5, bal);
            double trend = 1.45;
            double boost = 1.20;

            int total = LikeCurve.ComputeTotal(m, rr, x, trend, boost);
            Assert.AreEqual(477, total);
            Assert.AreEqual(20, card.ReachPercent);
        }

        [Test]
        public void Jitter_IsBounded()
        {
            double span = Cfg().RngJitterSpan;
            Assert.AreEqual(-0.5, (0.0 - 0.5) * span, 1e-9);
            Assert.AreEqual(0.0, (0.5 - 0.5) * span, 1e-9);
            Assert.AreEqual(0.4999, (0.9999 - 0.5) * span, 1e-9);

            // An authored format's weights, NOT FormatWeights.Balanced -- Balanced weighs
            // Freshness at 200 (not the LOCKED 250), so the 4 allocatable weights sum to
            // 800 there instead of 750, which is exactly the structural bound §5.1 relies on.
            FormatWeights weights = ContentDepthFixtures.Story().Weights;
            var ctx = new CreationContext(ContentDepthFixtures.Cooking(), ContentDepthFixtures.Story(), 0, EffortModifiers.None, 0, 1);
            var plan = new CreationPlan("cooking", "story", "", new[] { 4, 0, 4, 4, 4 });
            double[] noJitter = { 0.5, 0.5, 0.5, 0.5 };
            var state = new GameState();
            ScoreSet baseline = CreationScoring.Evaluate(plan, state, ctx, Cfg(), Bal(), null, noJitter);
            int sBaseline = ScoreWeighting.ScoreSum(baseline, weights);

            double sumAbsDelta = 0;
            int maxAbsDelta = 0;
            for (int postIndex = 0; postIndex < 1000; postIndex++)
            {
                var craftRng = new DeterministicRng(CreationRng.CraftSeed(1, postIndex));
                double[] jitter = CreationScoring.DrawJitter(ref craftRng);
                ScoreSet withJitter = CreationScoring.Evaluate(plan, state, ctx, Cfg(), Bal(), null, jitter);
                int s = ScoreWeighting.ScoreSum(withJitter, weights);
                int delta = Math.Abs(s - sBaseline);
                sumAbsDelta += delta;
                if (delta > maxAbsDelta) maxAbsDelta = delta;
            }

            Assert.LessOrEqual(maxAbsDelta, 2);
            Assert.Less(sumAbsDelta / 1000.0, 1.0);
        }

        // ---- Opportunity cards (tests 17-20) ----

        [Test]
        public void CraftStream_IsDisjointAndReproducible()
        {
            for (int i = 0; i < 1000; i += 97) // sampled, not exhaustive 1e6 -- keeps the suite fast
            {
                ulong craft = CreationRng.CraftSeed(1, i);
                for (int j = 0; j < 1000; j += 131)
                {
                    Assert.AreNotEqual(CreationRng.PostSeed(1, j), craft);
                }
            }

            var rngA = new DeterministicRng(CreationRng.CraftSeed(42, 7));
            var rngB = new DeterministicRng(CreationRng.CraftSeed(42, 7));
            double[] jitterA = CreationScoring.DrawJitter(ref rngA);
            double[] jitterB = CreationScoring.DrawJitter(ref rngB);
            CollectionAssert.AreEqual(jitterA, jitterB);
        }

        [Test]
        public void CardDraw_Deterministic()
        {
            var state = new GameState { Followers = 300 };
            var session1 = new CreationSession(state, Cfg(), Formats(), Cards(), null, EffortModifiers.None, Bal(), Topics(), _ => false, 0, 1);
            session1.TrySetConcept("cooking", "tutorial");
            session1.Commit(); // Concept -> Production
            session1.Commit(); // Production -> Polish (draws the cards)

            var session2 = new CreationSession(state, Cfg(), Formats(), Cards(), null, EffortModifiers.None, Bal(), Topics(), _ => false, 0, 1);
            session2.TrySetConcept("cooking", "tutorial");
            session2.Commit();
            session2.Commit();

            Assert.AreEqual(3, session1.Options.Count);
            Assert.AreEqual(session1.Options[0].Id, session2.Options[0].Id);
            Assert.AreEqual(session1.Options[1].Id, session2.Options[1].Id);
            Assert.IsTrue(session1.Options[2].IsSkip);
        }

        [Test]
        public void CardDraw_RespectsHistoryAndTriggers()
        {
            var stateWithHistory = new GameState { Followers = 300, RecentCardIds = { "card_trending_sound", "card_reshoot", "card_clickbait_thumb" } };
            var session = new CreationSession(stateWithHistory, Cfg(), Formats(), Cards(), null, EffortModifiers.None, Bal(), Topics(), _ => false, 0, 1);
            session.TrySetConcept("cooking", "tutorial");
            session.Commit(); // Concept -> Production
            session.Commit(); // Production -> Polish (draws the cards)

            // Only card_pin_comment (+ skip) remains eligible -- 3 excluded by history.
            Assert.AreEqual(2, session.Options.Count);
            Assert.AreEqual("card_pin_comment", session.Options[0].Id);
            Assert.IsTrue(session.Options[1].IsSkip);

            // Empty pool (everything real excluded) -> skip only, no throw.
            var emptyCards = new OpportunityCardCatalog(new[]
            {
                new OpportunityCardDef("card_ship_it", "Ship it as is.", "", 1.0f, OpportunityTrigger.Always, "", 0, 0, new int[5], 0, true),
            });
            var sessionEmpty = new CreationSession(new GameState { Followers = 300 }, Cfg(), Formats(), emptyCards, null, EffortModifiers.None, Bal(), Topics(), _ => false, 0, 1);
            sessionEmpty.TrySetConcept("cooking", "tutorial");
            sessionEmpty.Commit(); // Concept -> Production
            Assert.DoesNotThrow(() => sessionEmpty.Commit()); // Production -> Polish
            Assert.AreEqual(1, sessionEmpty.Options.Count);
            Assert.IsTrue(sessionEmpty.Options[0].IsSkip);
        }

        [Test]
        public void CardEffect_AppliesAfterClampAndReclamps()
        {
            var pushUpCard = new OpportunityCardDef("test_up", "", "", 1f, OpportunityTrigger.Always, "", 0, 0, new[] { 2, 0, 0, 0, 0 }, 0, false);
            var pushDownCard = new OpportunityCardDef("test_down", "", "", 1f, OpportunityTrigger.Always, "", 0, 0, new[] { -2, 0, 0, 0, 0 }, 0, false);

            var ctx = new CreationContext(ContentDepthFixtures.Cooking(), ContentDepthFixtures.Tutorial(), 0, EffortModifiers.None, 0, 1);
            var plan = new CreationPlan("cooking", "tutorial", "", new[] { 8, 0, 0, 0, 0 });
            var state = new GameState();

            ScoreSet atTen = CreationScoring.Evaluate(plan, state, ctx, Cfg(), Bal(), pushUpCard, new[] { 0.9999, 0.5, 0.5, 0.5 });
            Assert.AreEqual(10, atTen.Creativity); // was already 10, +2 re-clamps to 10

            var floorPlan = new CreationPlan("cooking", "tutorial", "", new[] { 0, 0, 0, 0, 0 });
            ScoreSet atOne = CreationScoring.Evaluate(floorPlan, state, ctx, Cfg(), Bal(), pushDownCard, new[] { 0.0, 0.5, 0.5, 0.5 });
            Assert.AreEqual(1, atOne.Creativity); // was already 1, -2 re-clamps to 1
        }

        // ---- Session state machine / facade (tests 14-16, 21-23) ----

        [Test]
        public void Session_StateMachine()
        {
            var state = new GameState { Followers = 300 };
            var session = new CreationSession(state, Cfg(), Formats(), Cards(), null, EffortModifiers.None, Bal(), Topics(), _ => false, 0, 1);

            Assert.IsFalse(session.TryAllocate(ScoreCategory.Creativity, 1)); // Concept, not Production

            Assert.IsTrue(session.TrySetConcept("cooking", "tutorial"));
            Assert.AreEqual(CreationStage.Concept, session.Stage);
            Assert.IsTrue(session.Commit());
            Assert.AreEqual(CreationStage.Production, session.Stage);

            Assert.IsFalse(session.TryChooseCard(0)); // Production, not Polish

            Assert.IsTrue(session.Commit()); // -> Polish
            Assert.AreEqual(CreationStage.Polish, session.Stage);

            int skipIndex = session.Options.Count - 1;
            Assert.IsTrue(session.TryChooseCard(skipIndex));
            Assert.IsTrue(session.Commit()); // -> Ready
            Assert.AreEqual(CreationStage.Ready, session.Stage);
        }

        [Test]
        public void CancelCreation_LeavesStateUntouched()
        {
            var state = new GameState { Followers = 300, Cash = 60, Seed = 1 };
            SimulationFacade facade = MakeFacade(state);

            int followersBefore = state.Followers;
            long cashBefore = state.Cash;
            int nextPostIndexBefore = state.NextPostIndex;
            int postsCountBefore = state.Posts.Count;
            var recentTopicsBefore = new List<string>(state.RecentTopicIds);
            var recentCardsBefore = new List<string>(state.RecentCardIds);

            CreationSession session = facade.BeginCreation();
            session.TrySetConcept("cooking", "tutorial");
            session.TryAllocate(ScoreCategory.Creativity, 3);
            facade.CancelCreation();

            Assert.IsNull(facade.Creation);
            Assert.AreEqual(followersBefore, state.Followers);
            Assert.AreEqual(cashBefore, state.Cash);
            Assert.AreEqual(nextPostIndexBefore, state.NextPostIndex);
            Assert.AreEqual(postsCountBefore, state.Posts.Count);
            CollectionAssert.AreEqual(recentTopicsBefore, state.RecentTopicIds);
            CollectionAssert.AreEqual(recentCardsBefore, state.RecentCardIds);
        }

        [Test]
        public void PreviewEqualsPublish()
        {
            var state = new GameState { Followers = 300, Seed = 1 };
            SimulationFacade facade = MakeFacade(state);

            CreationSession session = facade.BeginCreation();
            session.TrySetConcept("cooking", "tutorial");
            facade.CommitCreationStage();
            session.TryAllocate(ScoreCategory.Production, 6);
            session.TryAllocate(ScoreCategory.Visuals, 3);
            session.TryAllocate(ScoreCategory.Engagement, 3);
            facade.CommitCreationStage();
            int skipIndex = session.Options.Count - 1;
            session.TryChooseCard(skipIndex);

            ScoreSet preview = session.PreviewScores();
            int previewSRaw = ScoreWeighting.ScoreSum(preview, ContentDepthFixtures.Tutorial().Weights);

            facade.CommitCreationStage();
            CreationPlan plan = session.ToPlan();
            PublishAttempt attempt = facade.TryPublishPost(plan);

            Assert.IsTrue(attempt.Success);
            ContentPiece piece = attempt.Piece;
            Assert.AreEqual(preview.Creativity, piece.Creativity);
            Assert.AreEqual(preview.Freshness, piece.Freshness);
            Assert.AreEqual(preview.Visuals, piece.Visuals);
            Assert.AreEqual(preview.Production, piece.Production);
            Assert.AreEqual(preview.Engagement, piece.Engagement);

            // No burnout on this (first) post -- k=0, permille=1000 -- so the PRE-burnout
            // S_raw equals the published (post-burnout) ScoreSum exactly.
            Assert.AreEqual(previewSRaw, piece.ScoreSum);
        }

        [Test]
        public void RngParity_LegacyPathUntouched()
        {
            var stateA = new GameState { Seed = 777, Followers = 300 };
            SimulationFacade facadeA = MakeFacade(stateA, withCreation: false);
            ContentPiece piece = facadeA.PublishPost("gaming");

            var stateExpected = new GameState { Seed = 777 };
            ulong postSeed = CreationRng.PostSeed(777, 0);
            var rng = new DeterministicRng(postSeed);
            ScoreTriple expected = ScoreGenerator.Generate(stateExpected, ContentDepthFixtures.Gaming(), Profile(), Bal(), ref rng);
            double expectedU5 = rng.NextDouble();
            double expectedX = LikeCurve.RngFactor(expectedU5, Bal());

            Assert.AreEqual(expected.Creativity, piece.Creativity);
            Assert.AreEqual(expected.Freshness, piece.Freshness);
            Assert.AreEqual(expected.Visuals, piece.Visuals);
            Assert.AreEqual(expectedX, piece.RngFactor);
        }

        [Test]
        public void RngParity_PlanPathPreservesU5()
        {
            var stateLegacy = new GameState { Seed = 55, Followers = 300 };
            SimulationFacade facadeLegacy = MakeFacade(stateLegacy, withCreation: false);
            ContentPiece legacyPiece = facadeLegacy.PublishPost("cooking");

            var statePlan = new GameState { Seed = 55, Followers = 300 };
            SimulationFacade facadePlan = MakeFacade(statePlan);
            CreationSession session = facadePlan.BeginCreation();
            session.TrySetConcept("cooking", "tutorial");
            facadePlan.CommitCreationStage();
            facadePlan.CommitCreationStage();
            session.TryChooseCard(session.Options.Count - 1);
            facadePlan.CommitCreationStage();
            PublishAttempt attempt = facadePlan.TryPublishPost(session.ToPlan());

            Assert.IsTrue(attempt.Success);
            Assert.AreEqual(legacyPiece.RngFactor, attempt.Piece.RngFactor);
        }

        [Test]
        public void Facade_OptOut()
        {
            var state = new GameState { Seed = 1, Followers = 300 };
            SimulationFacade facade = MakeFacade(state, withCreation: false);

            Assert.IsNull(facade.Creation);
            Assert.Throws<InvalidOperationException>(() => facade.BeginCreation());

            ContentPiece piece = facade.PublishPost("gaming");
            Assert.IsNotNull(piece);
        }

        [Test]
        public void StageCommit_AdvancesExactlyOneTick()
        {
            var state = new GameState { Seed = 1, Followers = 300 };
            SimulationFacade facade = MakeFacade(state);
            facade.Clock.IsPaused = true;

            CreationSession session = facade.BeginCreation();
            session.TrySetConcept("cooking", "tutorial");
            Assert.IsTrue(facade.CommitCreationStage());
            Assert.AreEqual(1, facade.Clock.TotalTicks);
            Assert.IsTrue(facade.Clock.IsPaused);

            session.TryAllocate(ScoreCategory.Production, 3);
            Assert.IsTrue(facade.CommitCreationStage());
            Assert.AreEqual(2, facade.Clock.TotalTicks);
            Assert.IsTrue(facade.Clock.IsPaused);

            session.TryChooseCard(session.Options.Count - 1);
            Assert.IsTrue(facade.CommitCreationStage());
            Assert.AreEqual(3, facade.Clock.TotalTicks);
            Assert.IsTrue(facade.Clock.IsPaused);
        }

        // ---- helpers building the four worked creations (Spec C §9) ----

        private static (ScoreSet raw, OpportunityCardDef card) FullCreation1()
        {
            var ctx = new CreationContext(ContentDepthFixtures.Cooking(), ContentDepthFixtures.Tutorial(), 0, EffortModifiers.None, 0, 1);
            var plan = new CreationPlan("cooking", "tutorial", "", new[] { 0, 0, 3, 6, 3 });
            double[] jitter = { 0.5, 0.5, 0.5, 0.5 };
            ScoreSet raw = CreationScoring.Evaluate(plan, new GameState(), ctx, Cfg(), Bal(), null, jitter);
            return (raw, null); // "ship it as is" -- all deltas 0
        }

        private static (ScoreSet raw, OpportunityCardDef card) FullCreation2()
        {
            var ctx = new CreationContext(ContentDepthFixtures.Cooking(), ContentDepthFixtures.Tutorial(), 0, EffortModifiers.None, 0, 1);
            var plan = new CreationPlan("cooking", "tutorial", "", new[] { 6, 0, 0, 0, 6 });
            double[] jitter = { 0.5, 0.5, 0.5, 0.5 };
            ScoreSet raw = CreationScoring.Evaluate(plan, new GameState(), ctx, Cfg(), Bal(), null, jitter);
            return (raw, null);
        }

        // SPEC-content-gear.md §4/§10 (F-C9): the placeholder mid-kit is now built from
        // the REAL aggregation over the re-authored catalog -- ring light T1 + mic T1 +
        // phone T1 + PC T1 -- and produces the identical ten values (proved exactly by
        // GearEffortTests.GearEffort_MidKitMatchesSpecCPlaceholder), so this test's
        // expected numbers are unchanged.
        private static (ScoreSet raw, OpportunityCardDef card) FullCreation3()
        {
            var gear = GearEffects.AggregateEffort(new[] { "ringlight_t1", "mic_t1", "phone_t1", "pc_t1" }, GearEffortTests.BuildEffortCatalog());
            var ctx = new CreationContext(ContentDepthFixtures.Comedy(), ContentDepthFixtures.Challenge(), 2, gear, 0, 1);
            var plan = new CreationPlan("comedy", "challenge", "", new[] { 4, 0, 6, 1, 6 });
            double[] jitter = { 0.9, 0.2, 0.5, 0.7 };
            // "comedy at lag 2 in RecentTopicIds -> penalty 3 -> F = 7" (Spec C §9).
            var state = new GameState { RecentTopicIds = { "gaming", "comedy" } };
            ScoreSet raw = CreationScoring.Evaluate(plan, state, ctx, Cfg(), Bal(), null, jitter);
            var card = new OpportunityCardDef("card_trending_sound", "", "", 1f, OpportunityTrigger.Always, "", 0, 0, new[] { -1, 0, 0, 0, 2 }, 0, false);
            return (raw, card);
        }

        private static (ScoreSet raw, OpportunityCardDef card) FullCreation4()
        {
            var gear = GearEffects.AggregateEffort(new[] { "ringlight_t1", "mic_t1", "phone_t1", "pc_t1" }, GearEffortTests.BuildEffortCatalog());
            var ctx = new CreationContext(ContentDepthFixtures.Comedy(), ContentDepthFixtures.Review(), 2, gear, 0, 1);
            var plan = new CreationPlan("comedy", "review", "", new[] { 6, 0, 3, 6, 2 });
            double[] jitter = { 0.5, 0.5, 0.5, 0.5 };
            // "comedy again immediately -> lag 1, penalty 4 -> F = 6" (Spec C §9).
            var state = new GameState { RecentTopicIds = { "comedy", "gaming" } };
            ScoreSet raw = CreationScoring.Evaluate(plan, state, ctx, Cfg(), Bal(), null, jitter);
            var card = new OpportunityCardDef("card_clickbait_thumb", "", "", 0.8f, OpportunityTrigger.Always, "", 0, 0, new[] { -2, 0, 0, 0, 1 }, 20, false);
            return (raw, card);
        }

        private static ScoreSet Apply(ScoreSet raw, OpportunityCardDef card)
        {
            if (card == null) return raw;
            return new ScoreSet(
                Clamp(raw.Creativity + card.CategoryDelta[(int)ScoreCategory.Creativity]),
                raw.Freshness,
                Clamp(raw.Visuals + card.CategoryDelta[(int)ScoreCategory.Visuals]),
                Clamp(raw.Production + card.CategoryDelta[(int)ScoreCategory.Production]),
                Clamp(raw.Engagement + card.CategoryDelta[(int)ScoreCategory.Engagement]));
        }

        private static int Clamp(int v) => v < 1 ? 1 : v > 10 ? 10 : v;
    }
}
