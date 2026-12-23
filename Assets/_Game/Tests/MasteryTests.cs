using System.Collections.Generic;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Mastery;
using Game.Core.Scoring;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-content-mastery.md §10 tests 4-19 (tests 1-3 are DataValidationTests; test 20
    // is SaveMigrationTests; test 21 is SaveRoundTripTests; test 22 is SaveValidationTests).
    public class MasteryTests
    {
        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 300,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        private static List<TopicDef> Topics() => new List<TopicDef>
        {
            ContentDepthFixtures.Gaming(),
            ContentDepthFixtures.Cooking(),
            ContentDepthFixtures.Fitness(),
            ContentDepthFixtures.Comedy(),
        };

        private static OpportunityCardCatalog Cards()
        {
            return new OpportunityCardCatalog(new[]
            {
                new OpportunityCardDef("card_ship_it", "Ship it as is.", "",
                    1.0f, OpportunityTrigger.Always, "", 0, 0, new int[5], 0, true),
            });
        }

        // ---- XP / tiers (tests 4-6) ----

        [Test]
        public void MasteryXp_GainExactRows()
        {
            (int sRaw, int expectedXp)[] rows =
            {
                (3, 13), (12, 22), (17, 27), (18, 28), (21, 31), (24, 34), (30, 40),
            };

            foreach ((int sRaw, int expectedXp) in rows)
            {
                var state = new GameState();
                var svc = new MasteryService(state, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "gaming" });
                int gain = svc.GrantXp("gaming", sRaw);
                Assert.AreEqual(expectedXp, gain, $"sRaw {sRaw}");
                Assert.AreEqual(expectedXp, svc.XpFor("gaming"), $"sRaw {sRaw}");
            }
        }

        [Test]
        public void MasteryTier_ThresholdBoundaries()
        {
            (int xp, int expectedTier)[] rows =
            {
                (0, 0), (119, 0), (120, 1), (359, 1), (360, 2), (799, 2), (800, 3), (5000, 3),
            };

            foreach ((int xp, int expectedTier) in rows)
            {
                var state = new GameState { TopicMasteries = { new Game.Core.Mastery.TopicMastery { TopicId = "gaming", Xp = xp } } };
                var svc = new MasteryService(state, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "gaming" });
                Assert.AreEqual(expectedTier, svc.TierFor("gaming"), $"xp {xp}");
            }

            var empty = new MasteryService(new GameState(), new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "gaming" });
            Assert.AreEqual(0, empty.TierFor("nope"));

            string[] tierNames = { "Newbie", "Familiar", "Skilled", "Expert" };
            for (int i = 0; i < 4; i++) Assert.AreEqual(tierNames[i], empty.TierName(i));
        }

        [Test]
        public void MasteryLadder_PostCountsAtCalibrationScore()
        {
            var state = new GameState();
            var svc = new MasteryService(state, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "gaming" });

            int tierUpCount = 0;
            svc.MasteryTierUp += (_, __) => tierUpCount++;

            for (int post = 1; post <= 26; post++)
            {
                svc.GrantXp("gaming", 21); // gain 31/post
                if (post == 3) Assert.AreEqual(93, svc.XpFor("gaming"));
                if (post == 4) { Assert.AreEqual(124, svc.XpFor("gaming")); Assert.AreEqual(1, svc.TierFor("gaming")); }
                if (post == 11) Assert.AreEqual(341, svc.XpFor("gaming"));
                if (post == 12) { Assert.AreEqual(372, svc.XpFor("gaming")); Assert.AreEqual(2, svc.TierFor("gaming")); }
                if (post == 25) Assert.AreEqual(775, svc.XpFor("gaming"));
                if (post == 26) { Assert.AreEqual(806, svc.XpFor("gaming")); Assert.AreEqual(3, svc.TierFor("gaming")); }
            }

            Assert.AreEqual(3, tierUpCount);
        }

        // ---- HYPE (tests 7-9) ----

        [Test]
        public void HypePermille_ExactRows()
        {
            MasteryConfig cfg = MasteryConfig.Default();
            var state = new GameState();
            state.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "t1", Xp = 200 });   // tier 1
            state.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "t2", Xp = 500 });   // tier 2
            state.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "t3", Xp = 900 });   // tier 3
            var svc = new MasteryService(state, new GameClock(32.0, 8), cfg, new List<string> { "t0", "t1", "t2", "t3" });

            Assert.AreEqual(0, svc.HypePermilleFor(13, false, "t0"));    // H1
            Assert.AreEqual(15, svc.HypePermilleFor(14, false, "t0"));   // H2
            Assert.AreEqual(42, svc.HypePermilleFor(17, false, "t0"));   // H3
            Assert.AreEqual(78, svc.HypePermilleFor(21, false, "t0"));   // H4
            Assert.AreEqual(133, svc.HypePermilleFor(21, true, "t0"));   // H5
            Assert.AreEqual(103, svc.HypePermilleFor(21, false, "t1"));  // H6
            Assert.AreEqual(220, svc.HypePermilleFor(24, true, "t2"));   // H7
            Assert.AreEqual(306, svc.HypePermilleFor(28, true, "t3"));   // H8
            Assert.AreEqual(324, svc.HypePermilleFor(30, true, "t3"));   // H9
            Assert.AreEqual(0, svc.HypePermilleFor(12, true, "t3"));     // H10 (burnout gate)
        }

        [Test]
        public void HypeRoll_IsDeterministicAndDisjoint()
        {
            Assert.AreEqual(HypeRng.Seed(42, 7), HypeRng.Seed(42, 7));

            for (int i = 0; i < 1000; i += 97)
            {
                ulong hype = HypeRng.Seed(1, i);
                for (int j = 0; j < 1000; j += 131)
                {
                    Assert.AreNotEqual(CreationRng.PostSeed(1, j), hype);
                    Assert.AreNotEqual(CreationRng.CraftSeed(1, j), hype);
                    Assert.AreNotEqual(CreationRng.CardSeed(1, j), hype);
                }
            }

            // Exactly one draw even when permille is 0: a burnout post (S_eff 12 < 14,
            // Creation 4's own fixture) never hypes, and the externally-derived hypeU for
            // this (seed, postIndex) matches the actual outcome exactly -- proving neither
            // zero nor two draws happened.
            var state = new GameState { Seed = 55, Followers = 300 };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                null, null, null, null, null, null, null, null, null, null, null, null,
                MasteryConfig.Default());
            ContentPiece piece = facade.PublishPost("gaming");

            ulong hypeSeed = HypeRng.Seed(55, 0);
            var hypeRng = new DeterministicRng(hypeSeed);
            double expectedU = hypeRng.NextDouble();
            int expectedPermille = facade.Mastery.HypePermilleFor(piece.ScoreSum, facade.Trends.IsTrending("gaming"), "gaming");
            bool expectedHyped = (expectedU * 1000.0) < expectedPermille;

            Assert.AreEqual(expectedHyped, piece.WasHyped);
        }

        [Test]
        public void Hype_LikeChainExactRows()
        {
            // E-H1: Creation 3 goes hyped.
            int totalH1 = LikeCurve.ComputeTotal(1.352, 562.1037365484107, 1.0, 1.45, 1.0, 2.2);
            int noHypeH1 = LikeCurve.ComputeTotal(1.352, 562.1037365484107, 1.0, 1.45, 1.0, 1.0);
            int noTrendH1 = LikeCurve.ComputeTotal(1.352, 562.1037365484107, 1.0, 1.0, 1.0, 2.2);
            Assert.AreEqual(2424, totalH1);
            Assert.AreEqual(1322, totalH1 - noHypeH1);
            Assert.AreEqual(752, totalH1 - noTrendH1);

            // E-H2: Creation 1 goes hyped (no trend, no boost, tier 0).
            int totalH2 = LikeCurve.ComputeTotal(1.082, 541.0511776651531, 1.0, 1.0, 1.0, 2.2);
            int noHypeH2 = LikeCurve.ComputeTotal(1.082, 541.0511776651531, 1.0, 1.0, 1.0, 1.0);
            Assert.AreEqual(1288, totalH2);
            Assert.AreEqual(703, totalH2 - noHypeH2);

            // E-H3: Creation 4 cannot hype (S_eff 12 < 14) -- H forced to 1.0, bit-identical
            // to Spec C's Creation 4 (477).
            double m = LikeCurve.QualityMultiplier(12, BalanceConfig.Default());
            double rr = LikeCurve.Reach(300, 1.05f, BalanceConfig.Default());
            double x = LikeCurve.RngFactor(0.5, BalanceConfig.Default());
            int totalH3 = LikeCurve.ComputeTotal(m, rr, x, 1.45, 1.20, 1.0);
            Assert.AreEqual(477, totalH3);
        }

        [Test]
        public void Hype_OffIsBitIdentical()
        {
            BalanceConfig bal = BalanceConfig.Default();
            CreatorProfile profile = Profile();
            var state = new GameState { Seed = 999, Followers = 100 };
            var facade = new SimulationFacade(state, bal, profile, Topics()); // Mastery == null (opt-out)

            Assert.IsNull(facade.Mastery);

            for (int i = 0; i < 200; i++)
            {
                // Freshness depends on RecentTopicIds history -- snapshot it BEFORE this
                // publish call mutates it (the real facade computes freshness against the
                // pre-insert history too).
                var expectedState = new GameState { Seed = 999, RecentTopicIds = new List<string>(state.RecentTopicIds) };

                ContentPiece piece = facade.PublishPost("gaming");

                ulong postSeed = CreationRng.PostSeed(999, i);
                var rng = new DeterministicRng(postSeed);
                ScoreTriple expected = ScoreGenerator.Generate(expectedState, ContentDepthFixtures.Gaming(), profile, bal, ref rng);
                double u5 = rng.NextDouble();
                double x = LikeCurve.RngFactor(u5, bal);
                double m = LikeCurve.QualityMultiplier(expected.Sum, bal);
                double r = LikeCurve.Reach(100, 1.10f, bal); // followers never converts mid-loop -- no ticks advanced
                double trendMul = facade.Trends.MultiplierFor("gaming");
                int expectedTotal = LikeCurve.ComputeTotal(m, r, x, trendMul);

                Assert.AreEqual(expected.Creativity, piece.Creativity, $"post {i}");
                Assert.AreEqual(expected.Freshness, piece.Freshness, $"post {i}");
                Assert.AreEqual(expected.Visuals, piece.Visuals, $"post {i}");
                Assert.AreEqual(x, piece.RngFactor, $"post {i}");
                Assert.AreEqual(expectedTotal, piece.TotalLikesTarget, $"post {i}");
                CollectionAssert.AreEqual(LikeCurve.SplitDaily(expectedTotal, bal.CurveWeightsPerMille), piece.DailyLikes, $"post {i}");
                Assert.IsFalse(piece.WasHyped, $"post {i}");
                Assert.AreEqual(0, piece.HypeBonusLikes, $"post {i}");
            }
        }

        // ---- Specialization / churn / pivot (tests 11-16) ----

        [Test]
        public void Specialization_DerivationAndTieBreaks()
        {
            string SpecFor(params (string id, int xp)[] entries)
            {
                var state = new GameState();
                foreach (var e in entries) state.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = e.id, Xp = e.xp });
                var svc = new MasteryService(state, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "gaming", "cooking" });
                return svc.SpecializationTopicId;
            }

            Assert.AreEqual("", SpecFor());
            Assert.AreEqual("", SpecFor(("gaming", 119)));
            Assert.AreEqual("gaming", SpecFor(("gaming", 120)));
            Assert.AreEqual("cooking", SpecFor(("gaming", 360), ("cooking", 800)));
            Assert.AreEqual("cooking", SpecFor(("gaming", 800), ("cooking", 900)));
            Assert.AreEqual("gaming", SpecFor(("gaming", 800), ("cooking", 800))); // catalog order tie-break
        }

        private static (MasteryService svc, GameState state, GameClock clock) MakeChurnRig(int followers, int postedTier, bool grace)
        {
            var state = new GameState { Followers = followers };
            state.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "spec", Xp = 900 }); // Expert specialist

            int postedXp = postedTier switch { 0 => 50, 1 => 200, 2 => 500, _ => 900 };
            state.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "posted", Xp = postedXp });

            var clock = new GameClock(32.0, 8);
            if (grace) state.LastPivotAnnounceTick = 0; // clock stays at 0 -> grace window covers it

            var svc = new MasteryService(state, clock, MasteryConfig.Default(), new List<string> { "spec", "posted" });
            return (svc, state, clock);
        }

        [Test]
        public void OffSpecChurn_ExactRows()
        {
            (int followers, int postedTier, bool grace, int expected)[] rows =
            {
                (100, 0, false, 0), (100, 1, false, 0), (100, 2, false, 0), (100, 3, false, 0),
                (249, 0, false, 0), (250, 0, false, 1),
                (1000, 0, false, 4), (1000, 1, false, 3), (1000, 2, false, 1), (1000, 3, false, 0), (1000, 0, true, 1),
                (10000, 0, false, 40), (10000, 1, false, 30), (10000, 2, false, 16), (10000, 3, false, 0), (10000, 0, true, 10),
                (10250, 0, false, 40),
                (100000, 0, false, 40), (100000, 1, false, 40), (100000, 2, false, 40), (100000, 3, false, 0),
            };

            foreach ((int followers, int postedTier, bool grace, int expected) in rows)
            {
                (MasteryService svc, GameState state, _) = MakeChurnRig(followers, postedTier, grace);
                int churn = svc.ApplyOffSpecChurn("posted");
                Assert.AreEqual(expected, churn, $"followers {followers} tier {postedTier} grace {grace}");
            }
        }

        [Test]
        public void OffSpecChurn_GatesAndFunnel()
        {
            // Below Expert: no churn even off-spec.
            var stateA = new GameState { Followers = 10000 };
            stateA.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "spec", Xp = 500 }); // tier 2, not Expert
            stateA.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "posted", Xp = 50 });
            var svcA = new MasteryService(stateA, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "spec", "posted" });
            Assert.AreEqual(0, svcA.ApplyOffSpecChurn("posted"));

            // On the spec topic itself: no churn.
            (MasteryService svc, GameState state, _) = MakeChurnRig(10000, 0, false);
            Assert.AreEqual(0, svc.ApplyOffSpecChurn("spec"));
            Assert.AreEqual(10000, state.Followers);

            // FollowersChanged fires once, negative delta, only when churn != 0.
            (MasteryService svcB, GameState stateB, _) = MakeChurnRig(10000, 0, false);
            var calls = new List<(int total, int delta)>();
            svcB.FollowersChanged += (total, delta) => calls.Add((total, delta));
            int churnB = svcB.ApplyOffSpecChurn("posted");
            Assert.AreEqual(40, churnB);
            Assert.AreEqual(1, calls.Count);
            Assert.Less(calls[0].delta, 0);
            Assert.AreEqual(9960, calls[0].total);

            // Followers never below 0.
            (MasteryService svcC, GameState stateC, _) = MakeChurnRig(5, 0, false);
            int churnC = svcC.ApplyOffSpecChurn("posted");
            Assert.GreaterOrEqual(stateC.Followers, 0);
            Assert.LessOrEqual(churnC, 5);

            // ClaimedMilestoneIds unchanged after a churn that drops the player back under
            // a claimed threshold; no cash credited (Milestones never unclaims).
            var milestoneCatalog = new MilestoneCatalog(new[] { new MilestoneDef("m_10k", 10000, "10K", "10K", "", 0) });
            var stateD = new GameState { Followers = 10000, Cash = 0 };
            stateD.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "spec", Xp = 900 });
            stateD.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "posted", Xp = 50 });
            var wallet = new Wallet(stateD);
            var milestones = new MilestoneService(stateD, milestoneCatalog, wallet);
            var svcD = new MasteryService(stateD, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "spec", "posted" });
            svcD.FollowersChanged += (total, _) => milestones.Evaluate(total);
            Assert.IsTrue(milestones.IsClaimed("m_10k"));

            int churnD = svcD.ApplyOffSpecChurn("posted");
            Assert.AreEqual(40, churnD);
            Assert.AreEqual(9960, stateD.Followers);
            Assert.IsTrue(milestones.IsClaimed("m_10k")); // still claimed -- never unclaimed
            Assert.AreEqual(0, stateD.Cash); // no re-payment
        }

        [Test]
        public void Pivot_CooldownAndGraceBoundaries()
        {
            (int last, int totalTicks, bool grace, bool canAnnounce, int graceDaysRemaining, int daysUntilAvailable)[] rows =
            {
                (-1, 40, false, true, 0, 0),
                (100, 100, true, false, 7, 21),
                (100, 155, true, false, 1, 15),
                (100, 156, false, false, 0, 14),
                (100, 267, false, false, 0, 1),
                (100, 268, false, true, 0, 0),
            };

            foreach ((int last, int totalTicks, bool grace, bool canAnnounce, int graceDaysRemaining, int daysUntilAvailable) in rows)
            {
                var state = new GameState { LastPivotAnnounceTick = last };
                var clock = new GameClock(32.0, 8);
                clock.RestoreTo(totalTicks);
                var svc = new MasteryService(state, clock, MasteryConfig.Default(), new List<string>());

                Assert.AreEqual(grace, svc.IsPivotGraceActive, $"last{last} tick{totalTicks}: grace");
                Assert.AreEqual(canAnnounce, svc.CanAnnouncePivot, $"last{last} tick{totalTicks}: canAnnounce");
                Assert.AreEqual(graceDaysRemaining, svc.PivotGraceDaysRemaining, $"last{last} tick{totalTicks}: graceDaysRemaining");
                Assert.AreEqual(daysUntilAvailable, svc.DaysUntilPivotAvailable, $"last{last} tick{totalTicks}: daysUntilAvailable");
            }
        }

        [Test]
        public void Pivot_TryAnnounce()
        {
            // P1 as an Expert -> true, tick stamped, PivotAnnounced fired once.
            var state = new GameState { LastPivotAnnounceTick = -1 };
            state.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "gaming", Xp = 900 });
            var clock = new GameClock(32.0, 8);
            clock.RestoreTo(40);
            var svc = new MasteryService(state, clock, MasteryConfig.Default(), new List<string> { "gaming" });

            int fired = 0;
            svc.PivotAnnounced += () => fired++;
            int ticksBefore = clock.TotalTicks;

            Assert.IsTrue(svc.TryAnnouncePivot());
            Assert.AreEqual(40, state.LastPivotAnnounceTick);
            Assert.AreEqual(1, fired);
            Assert.AreEqual(ticksBefore, clock.TotalTicks); // no ticks consumed

            // From P2 (still in grace/cooldown) -> false, 0 events, no mutation.
            int firedAgain = 0;
            svc.PivotAnnounced += () => firedAgain++;
            Assert.IsFalse(svc.TryAnnouncePivot());
            Assert.AreEqual(40, state.LastPivotAnnounceTick); // unchanged
            Assert.AreEqual(0, firedAgain);

            // As a non-Expert -> false, 0 events.
            var stateNonExpert = new GameState { LastPivotAnnounceTick = -1 };
            stateNonExpert.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "gaming", Xp = 500 }); // tier 2
            var svcNonExpert = new MasteryService(stateNonExpert, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "gaming" });
            int nonExpertFired = 0;
            svcNonExpert.PivotAnnounced += () => nonExpertFired++;
            Assert.IsFalse(svcNonExpert.TryAnnouncePivot());
            Assert.AreEqual(-1, stateNonExpert.LastPivotAnnounceTick);
            Assert.AreEqual(0, nonExpertFired);
        }

        [Test]
        public void Pivot_SoftensChurn()
        {
            (MasteryService outsideGrace10k, _, _) = MakeChurnRig(10000, 0, false);
            Assert.AreEqual(40, outsideGrace10k.ApplyOffSpecChurn("posted"));

            (MasteryService insideGrace10k, _, _) = MakeChurnRig(10000, 0, true);
            Assert.AreEqual(10, insideGrace10k.ApplyOffSpecChurn("posted"));

            (MasteryService outsideGrace100k, _, _) = MakeChurnRig(100000, 0, false);
            Assert.AreEqual(40, outsideGrace100k.ApplyOffSpecChurn("posted"));

            (MasteryService insideGrace100k, _, _) = MakeChurnRig(100000, 0, true);
            Assert.AreEqual(10, insideGrace100k.ApplyOffSpecChurn("posted")); // grace applies AFTER the cap
        }

        // ---- Facade / CreationSession feeding (tests 17-19) ----

        [Test]
        public void MasteryProvider_FeedsCreation()
        {
            CreationConfig cfg = CreationConfig.Default();
            var state = new GameState();
            state.TopicMasteries.Add(new Game.Core.Mastery.TopicMastery { TopicId = "gaming", Xp = 500 }); // tier 2
            var mastery = new MasteryService(state, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "gaming" });

            var session = new CreationSession(state, cfg, ContentDepthFixtures.Catalog(), null, mastery, EffortModifiers.None,
                BalanceConfig.Default(), ContentDepthFixtures.TopicsById(), _ => false, 0, 1);
            session.TrySetConcept("gaming", "tutorial");
            Assert.AreEqual(cfg.EffortBudget(0, 2), session.EffortBudget);
            Assert.AreEqual(12 + 2, session.EffortBudget);

            var sessionNull = new CreationSession(state, cfg, ContentDepthFixtures.Catalog(), null, null, EffortModifiers.None,
                BalanceConfig.Default(), ContentDepthFixtures.TopicsById(), _ => false, 0, 1);
            sessionNull.TrySetConcept("gaming", "tutorial");
            Assert.AreEqual(12 + 0, sessionNull.EffortBudget);
        }

        [Test]
        public void Publish_GrantsXpOnBothOverloads()
        {
            var stateLegacy = new GameState { Seed = 1, Followers = 300 };
            var facadeLegacy = new SimulationFacade(stateLegacy, BalanceConfig.Default(), Profile(), Topics(),
                null, null, null, null, null, null, null, null, null, null, null, null,
                MasteryConfig.Default());
            ContentPiece legacyPiece = facadeLegacy.PublishPost("gaming");
            int expectedXp = 10 + legacyPiece.ScoreSum; // no burnout on first post -- ScoreSum == S_raw here
            Assert.AreEqual(expectedXp, facadeLegacy.Mastery.XpFor("gaming"));

            var statePlan = new GameState { Seed = 1, Followers = 300 };
            var facadePlan = new SimulationFacade(statePlan, BalanceConfig.Default(), Profile(), Topics(),
                null, null, null, null, null, null, null, null, ContentDepthFixtures.Catalog(), Cards(), null, null,
                MasteryConfig.Default());
            CreationSession session = facadePlan.BeginCreation();
            session.TrySetConcept("cooking", "tutorial");
            facadePlan.CommitCreationStage();
            session.TryAllocate(ScoreCategory.Production, 6);
            facadePlan.CommitCreationStage();
            session.TryChooseCard(session.Options.Count - 1);
            facadePlan.CommitCreationStage();
            PublishAttempt attempt = facadePlan.TryPublishPost(session.ToPlan());
            int expectedPlanXp = 10 + attempt.Piece.ScoreSum;
            Assert.AreEqual(expectedPlanXp, facadePlan.Mastery.XpFor("cooking"));
        }

        [Test]
        public void Facade_MasteryOptOut()
        {
            var state = new GameState { Seed = 1, Followers = 300 };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics());

            Assert.IsNull(facade.Mastery);

            ContentPiece piece = facade.PublishPost("gaming");
            Assert.IsFalse(piece.WasHyped);
            Assert.AreEqual(0, piece.HypeBonusLikes);
            Assert.AreEqual(0, piece.OffSpecChurn);
        }
    }
}
