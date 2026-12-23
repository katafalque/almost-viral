using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Scoring;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-events.md §10 tests 21-24 (like-curve & publish integration).
    public class EventEffectTests
    {
        private static List<TopicDef> Topics() => new List<TopicDef>
        {
            new TopicDef("gaming", 1.10f, 1.00f),
            new TopicDef("cooking", 1.00f, 1.00f),
            new TopicDef("fitness", 0.95f, 1.00f),
        };

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 100,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        private static EventChoiceDef Choice(string label, int followers, int boost, string result = "result") =>
            new EventChoiceDef(label, result, new EventEffects(followers, boost));

        // A single-choice viral-style event granting +30% next-post reach, always fires
        // (chance 1.0), no cooldown, no follower gate.
        private static EventDef BoostDef(int boostPercent, string id = "evt_boost") => new EventDef(
            id, EventKind.Viral, 1f, EventTriggerMask.Any, 0, 0, "from", "body",
            new List<EventChoiceDef> { Choice("Whoa!", 0, boostPercent) }, 0);

        private static EventDef NeutralDef(string id = "evt_neutral") => new EventDef(
            id, EventKind.Comment, 1f, EventTriggerMask.Any, 0, 0, "from", "body",
            new List<EventChoiceDef> { Choice("Ok", 0, 0) }, 0);

        private static (GameState state, SimulationFacade facade) MakeRigWithEvents(
            int seed, int followers, EventDef def, double chance = 1.0)
        {
            var state = new GameState { Seed = seed, Followers = followers };
            var catalog = new EventCatalog(new[] { def });
            var cfg = new EventConfig { PublishTriggerChance = chance, DayTriggerChance = chance, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };
            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), events: catalog, eventCfg: cfg);
            return (state, facade);
        }

        [Test]
        public void PublishPost_ConsumesBoostExactlyOnce()
        {
            (GameState state, SimulationFacade facade) = MakeRigWithEvents(1, 100, BoostDef(30), chance: 0.0);

            // Directly grant the boost via a forced event resolve (chance 0 keeps the
            // catalog inert otherwise).
            facade.Events.DebugForceRaise("evt_boost");
            facade.Events.Resolve(0);
            Assert.AreEqual(30, state.NextPostReachBonusPercent);

            ContentPiece a = facade.PublishPost("gaming");
            Assert.AreEqual(30, a.BoostBonusPercent);
            Assert.AreEqual(0, state.NextPostReachBonusPercent);

            ContentPiece b = facade.PublishPost("gaming");
            Assert.AreEqual(0, b.BoostBonusPercent);
        }

        // SPEC-economy-time.md §11.4: TryPublishPost_BlockedByEnergy_DoesNotConsumeBoost
        // was retired (rather than renamed) when energy was removed and no funds gate
        // existed yet, per the impl-p2a dispatch note above (now historical). Restored
        // here, per its own suggested name, now that Spec A's InsufficientFunds exists --
        // this closes the coverage hole the P2a gate flagged as the most important
        // carry-forward: "a blocked publish must not consume the one-shot boost" was
        // completely untested with energy gone.
        [Test]
        public void TryPublishPost_BlockedByFunds_DoesNotConsumeBoost()
        {
            var state = new GameState { Seed = 1, Followers = 100, Cash = 0 };
            var catalog = new EventCatalog(new[] { BoostDef(30) });
            var cfg = new EventConfig { PublishTriggerChance = 0.0, DayTriggerChance = 0.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };

            var budgets = new BudgetTierCatalog(new[]
            {
                new BudgetTierDef("budget_scrappy", 0, 0, 0, 0.0, 0.0, new[] { 1000 }, new[] { 0 }),
                new BudgetTierDef("budget_premium", 1, 80, 3, 0.9, 0.9, new[] { 150, 350, 500 }, new[] { 120, 40, -10 }),
            });
            var formats = new FormatCatalog(new[] { new FormatDef("vlog", FormatWeights.Balanced, new double[5], 0) });

            var facade = new SimulationFacade(state, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), events: catalog, eventCfg: cfg,
                formats: formats, budgets: budgets);

            facade.Events.DebugForceRaise("evt_boost");
            facade.Events.Resolve(0);
            Assert.AreEqual(30, state.NextPostReachBonusPercent);

            var blockedPlan = new CreationPlan("gaming", "vlog", "", new[] { 0, 0, 0, 0, 0 }, "budget_premium");
            PublishAttempt blocked = facade.TryPublishPost(blockedPlan);
            Assert.IsFalse(blocked.Success);
            Assert.AreEqual(PublishBlockReason.InsufficientFunds, blocked.Reason);
            Assert.AreEqual(30, state.NextPostReachBonusPercent, "a blocked publish must not consume the one-shot boost");

            var freePlan = new CreationPlan("gaming", "vlog", "", new[] { 0, 0, 0, 0, 0 }, "budget_scrappy");
            PublishAttempt success = facade.TryPublishPost(freePlan);
            Assert.IsTrue(success.Success);
            Assert.AreEqual(30, success.Piece.BoostBonusPercent, "the boost survives to the next successful publish");
            Assert.AreEqual(0, state.NextPostReachBonusPercent);
        }

        // W-E2 semantics (SPEC-events.md §11), computed against the real seed's actual
        // generated scores rather than hardcoding W-E2's isolated M=1.000/R=300 preconditions
        // — mirrors SimulationFacadeTests.PublishPost_OnTrend_StampsFlagAndExactBonus exactly.
        [Test]
        public void PublishPost_OnTrendAndBoosted_AttributesTrendAgainstBoostedBaseline()
        {
            (GameState state, SimulationFacade facade) = MakeRigWithEvents(12345, 100, BoostDef(30), chance: 0.0);
            BalanceConfig cfg = BalanceConfig.Default();
            string trendingId = facade.Trends.CurrentTopicId;
            Assert.IsNotNull(trendingId);
            TopicDef topic = Topics().Find(t => t.Id == trendingId);

            facade.Events.DebugForceRaise("evt_boost");
            facade.Events.Resolve(0);

            ContentPiece piece = facade.PublishPost(trendingId);

            Assert.IsTrue(piece.WasOnTrend);
            Assert.AreEqual(30, piece.BoostBonusPercent);

            double m = LikeCurve.QualityMultiplier(piece.ScoreSum, cfg);
            double r = LikeCurve.Reach(100, topic.AudienceScale, cfg);
            int expectedTotal = LikeCurve.ComputeTotal(m, r, piece.RngFactor, 1.45, 1.30);
            int expectedBaseline = LikeCurve.ComputeTotal(m, r, piece.RngFactor, 1.0, 1.30);

            Assert.AreEqual(expectedTotal, piece.TotalLikesTarget);
            Assert.AreEqual(Math.Max(0, expectedTotal - expectedBaseline), piece.TrendBonusLikes);
        }

        // The RNG-stream-discipline guard (mirrors SPEC-trends.md test 8).
        [Test]
        public void PublishPost_ScoresAndRngFactor_AreUnchangedByEvents()
        {
            string[] sequence =
            {
                "gaming", "cooking", "fitness", "gaming", "cooking", "fitness", "gaming", "cooking",
                "fitness", "gaming", "cooking", "fitness", "gaming", "cooking", "fitness", "gaming",
                "cooking", "fitness", "gaming", "cooking",
            };

            var stateWith = new GameState { Seed = 12345, Followers = 100 };
            var catalog = new EventCatalog(new[] { NeutralDef() });
            var cfgAlwaysFire = new EventConfig { PublishTriggerChance = 1.0, DayTriggerChance = 1.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };
            var facadeWith = new SimulationFacade(stateWith, BalanceConfig.Default(), Profile(), Topics(),
                trends: TrendConfig.Default(), events: catalog, eventCfg: cfgAlwaysFire);
            facadeWith.EventRaised += def => facadeWith.Events.Resolve(0); // always neutral choice

            var stateWithout = new GameState { Seed = 12345, Followers = 100 };
            var facadeWithout = new SimulationFacade(stateWithout, BalanceConfig.Default(), Profile(), Topics(), trends: TrendConfig.Default());

            foreach (string topicId in sequence)
            {
                facadeWith.PublishPost(topicId);
                facadeWithout.PublishPost(topicId);
            }

            for (int i = 0; i < sequence.Length; i++)
            {
                ContentPiece a = stateWith.Posts[i];
                ContentPiece b = stateWithout.Posts[i];
                Assert.AreEqual(a.Creativity, b.Creativity, $"post {i} Creativity diverged.");
                Assert.AreEqual(a.Freshness, b.Freshness, $"post {i} Freshness diverged.");
                Assert.AreEqual(a.Visuals, b.Visuals, $"post {i} Visuals diverged.");
                Assert.AreEqual(a.RngFactor, b.RngFactor, $"post {i} RngFactor diverged.");
                Assert.AreEqual(a.TotalLikesTarget, b.TotalLikesTarget, $"post {i} TotalLikesTarget diverged.");
            }
        }
    }
}
