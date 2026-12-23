using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Mastery;
using Game.Core.Saves;
using NUnit.Framework;

namespace Game.Tests
{
    public class SaveValidationTests
    {
        // The SPEC-save-load.md §4.6 canonical fixture (same shape as SaveRoundTripTests'
        // helper — duplicated locally since test fixtures stay independent).
        private static GameState BuildCanonicalState()
        {
            var post0 = new ContentPiece
            {
                PostIndex = 0,
                TopicId = "gaming",
                Creativity = 7,
                Freshness = 10,
                Visuals = 6,
                ScoreSum = 23,
                RngFactor = 0.9612345678901234,
                PublishTickAbsolute = 12,
                TotalLikesTarget = 412,
                DailyLikes = new[] { 87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2 },
                LikesSoFar = 296,
                FollowersGained = 22,
                PendingFollowerFraction = 0.4218750000000001,
                DaysCompleted = 3,
            };

            var post1 = new ContentPiece
            {
                PostIndex = 1,
                TopicId = "fitness",
                Creativity = 6,
                Freshness = 6,
                Visuals = 8,
                ScoreSum = 20,
                RngFactor = 1.0453210987654321,
                PublishTickAbsolute = 33,
                TotalLikesTarget = 158,
                DailyLikes = new[] { 33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1 },
                LikesSoFar = 33,
                FollowersGained = 3,
                PendingFollowerFraction = 0.7999999999999999,
                DaysCompleted = 1,
            };

            return new GameState
            {
                Seed = 12345,
                Followers = 137,
                NextPostIndex = 2,
                ClockTotalTicks = 41,
                RecentTopicIds = new List<string> { "fitness", "gaming", "gaming" },
                Posts = new List<ContentPiece> { post0, post1 },
            };
        }

        private static InMemorySaveFileStore SeedStoreWithCanonicalState(BalanceConfig cfg)
        {
            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(BuildCanonicalState(), cfg);
            return store;
        }

        // Spec test 10: Load_UnknownTopicId_KeepsPostAndWarns.
        [Test]
        public void Load_UnknownTopicId_KeepsPostAndWarns()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            InMemorySaveFileStore store = SeedStoreWithCanonicalState(cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, new[] { "gaming" });

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(2, result.State.Posts.Count);

            ContentPiece p1 = result.State.Posts.Find(p => p.PostIndex == 1);
            Assert.AreEqual("fitness", p1.TopicId);

            CollectionAssert.Contains(result.Warnings, "unknown-topic-id:fitness@post1");
            CollectionAssert.Contains(result.Warnings, "unknown-topic-id-in-history:fitness");
        }

        // Spec test 12: Load_NextPostIndexBehindMaxPostIndex_IsRepaired.
        [Test]
        public void Load_NextPostIndexBehindMaxPostIndex_IsRepaired()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildCanonicalState();
            state.NextPostIndex = 1; // behind max postIndex (1)

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(2, result.State.NextPostIndex);
            CollectionAssert.Contains(result.Warnings, "next-post-index-repaired:1->2");
        }

        // Spec test 22 (part 2): Load_UnknownGearId_KeepsItAndWarns.
        [Test]
        public void Load_UnknownGearId_KeepsItAndWarns()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildCanonicalState();
            state.OwnedGearIds = new List<string> { "mic_t1", "phone_t1", "ringlight_t2" };

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null, new[] { "mic_t1" });

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            CollectionAssert.AreEqual(new[] { "mic_t1", "phone_t1", "ringlight_t2" }, result.State.OwnedGearIds);
            CollectionAssert.Contains(result.Warnings, "unknown-gear-id:phone_t1");
            CollectionAssert.Contains(result.Warnings, "unknown-gear-id:ringlight_t2");

            // Mirrors the "mic_t1 only" known set above: a catalog that only resolves
            // mic_t1 (phone_t1/ringlight_t2 absent, same as the asset having been
            // renamed/removed — S9's "inert until the asset returns" semantics).
            var catalog = new GearCatalog(new[]
            {
                new GearDef("mic_t1", "mic", 1, 150, ScoreAxis.Creativity, 0.3, -0.6),
            });
            ScoreModifiers mods = GearEffects.Aggregate(result.State.OwnedGearIds, catalog);
            Assert.AreEqual(0.3, mods.CreativityBaselineBonus, 1e-9); // mic_t1 only
            Assert.AreEqual(-0.6, mods.CreativityVarianceDelta, 1e-9);
            Assert.AreEqual(0.0, mods.VisualsBaselineBonus, 1e-9);
            Assert.AreEqual(0.0, mods.VisualsVarianceDelta, 1e-9);
        }

        // Spec test 22 (part 3): Load_NegativeCash_IsCorruption.
        [Test]
        public void Load_NegativeCash_IsCorruption()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildCanonicalState();
            state.Cash = -1;

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.RecoveredFromCorruption, result.Outcome);
            StringAssert.Contains("cash", result.FailureDetail);
            Assert.IsNotNull(result.BackupPath);
        }

        // Spec test 15: Load_TicksPerDayChanged_WarnsAndRecomputesWithCurrentConfig.
        [Test]
        public void Load_TicksPerDayChanged_WarnsAndRecomputesWithCurrentConfig()
        {
            BalanceConfig writeCfg = BalanceConfig.Default(); // TicksPerGameDay == 8
            InMemorySaveFileStore store = SeedStoreWithCanonicalState(writeCfg);

            BalanceConfig loadCfg = BalanceConfig.Default();
            loadCfg.TicksPerGameDay = 4;
            var service = new SaveService(store);

            LoadResult result = service.Load(loadCfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            CollectionAssert.Contains(result.Warnings, "ticks-per-day-changed:8->4");

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(56, p0.TickLikes.Length);
        }

        // SPEC-trends.md §9 test 20: the existing v2 canonical fixture WITHOUT the two new
        // trend keys still loads as v2 (no migration), and every post defaults
        // WasOnTrend=false / TrendBonusLikes=0 -- with every other field byte-identical,
        // including RngFactor exactly. This is the literal pre-trend
        // Save_ProducesExpectedJsonText fixture text, verbatim, seeded directly.
        // SPEC-energy.md §6.6 item 4: renamed — a pre-trend v2 payload now DOES migrate
        // (v2->v3, adding the energy sentinel), so "DoesNotMigrate" was no longer true.
        // LoadedFromVersion == 2 stays (it migrated FROM v2); SchemaVersion bumps to 3.
        [Test]
        public void Load_PreTrendV2Payload_DefaultsTrendFieldsAndMigratesToV3()
        {
            const string preTrendV2Json =
                "{\n  \"schemaVersion\": 2,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 12345,\n    \"followers\": 137,\n    \"cash\": 342,\n    \"nextPostIndex\": 2,\n    \"clockTotalTicks\": 41,\n    \"ownedGearIds\": [\"mic_t1\", \"ringlight_t1\"],\n    \"recentTopicIds\": [\"fitness\", \"gaming\", \"gaming\"],\n    \"posts\": [\n      {\n        \"postIndex\": 0,\n        \"topicId\": \"gaming\",\n        \"creativity\": 7,\n        \"freshness\": 10,\n        \"visuals\": 6,\n        \"scoreSum\": 23,\n        \"rngFactor\": 0.9612345678901234,\n        \"publishTickAbsolute\": 12,\n        \"totalLikesTarget\": 412,\n        \"dailyLikes\": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],\n        \"likesSoFar\": 296,\n        \"followersGained\": 22,\n        \"pendingFollowerFraction\": 0.42187500000000011,\n        \"cashEarned\": 18,\n        \"pendingCashMicros\": 658500,\n        \"daysCompleted\": 3\n      },\n      {\n        \"postIndex\": 1,\n        \"topicId\": \"fitness\",\n        \"creativity\": 6,\n        \"freshness\": 6,\n        \"visuals\": 8,\n        \"scoreSum\": 20,\n        \"rngFactor\": 1.045321098765432,\n        \"publishTickAbsolute\": 33,\n        \"totalLikesTarget\": 158,\n        \"dailyLikes\": [33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1],\n        \"likesSoFar\": 33,\n        \"followersGained\": 3,\n        \"pendingFollowerFraction\": 0.79999999999999993,\n        \"cashEarned\": 2,\n        \"pendingCashMicros\": 123456,\n        \"daysCompleted\": 1\n      }\n    ]\n  }\n}";

            var store = new InMemorySaveFileStore();
            store.SeedContents(preTrendV2Json);
            BalanceConfig cfg = BalanceConfig.Default();
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(2, result.LoadedFromVersion);
            Assert.AreEqual(SaveService.CurrentSchemaVersion, result.State.SchemaVersion);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            ContentPiece p1 = result.State.Posts.Find(p => p.PostIndex == 1);
            Assert.IsFalse(p0.WasOnTrend);
            Assert.AreEqual(0, p0.TrendBonusLikes);
            Assert.IsFalse(p1.WasOnTrend);
            Assert.AreEqual(0, p1.TrendBonusLikes);

            Assert.AreEqual(12345, result.State.Seed);
            Assert.AreEqual(137, result.State.Followers);
            Assert.AreEqual(342, result.State.Cash);
            Assert.AreEqual(2, result.State.NextPostIndex);
            Assert.AreEqual(41, result.State.ClockTotalTicks);
            CollectionAssert.AreEqual(new[] { "mic_t1", "ringlight_t1" }, result.State.OwnedGearIds);
            CollectionAssert.AreEqual(new[] { "fitness", "gaming", "gaming" }, result.State.RecentTopicIds);

            Assert.AreEqual("gaming", p0.TopicId);
            Assert.AreEqual(0.9612345678901234, p0.RngFactor);
            Assert.AreEqual(412, p0.TotalLikesTarget);
            Assert.AreEqual(296, p0.LikesSoFar);
            Assert.AreEqual(22, p0.FollowersGained);
            Assert.AreEqual(18, p0.CashEarned);
            Assert.AreEqual(658500, p0.PendingCashMicros);
            Assert.AreEqual(3, p0.DaysCompleted);

            Assert.AreEqual("fitness", p1.TopicId);
            Assert.AreEqual(1.045321098765432, p1.RngFactor);
        }

        // SPEC-trends.md §9 test 20 (part 2): Load_BadTrendBonus_IsRepairedWithWarning --
        // S12 (negative -> clamp to 0) and S13 (exceeds total -> clamp to total).
        [Test]
        public void Load_BadTrendBonus_IsRepairedWithWarning_Negative()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildCanonicalState();
            state.Posts[0].TrendBonusLikes = -5;

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(0, p0.TrendBonusLikes);
            CollectionAssert.Contains(result.Warnings, "trend-bonus-negative@post0");
        }

        [Test]
        public void Load_BadTrendBonus_IsRepairedWithWarning_ExceedsTotal()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildCanonicalState();
            state.Posts[0].TrendBonusLikes = state.Posts[0].TotalLikesTarget + 500;

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(p0.TotalLikesTarget, p0.TrendBonusLikes);
            CollectionAssert.Contains(result.Warnings, "trend-bonus-exceeds-total@post0");
        }

        // SPEC-events.md §10 test 28: the "v3 stays v3" proof — an existing v3 fixture
        // WITHOUT the five new event keys loads clean, defaults everything, and every
        // other field (incl. RngFactor exactly) is byte-identical.
        [Test]
        public void Load_PreEventV3Payload_DefaultsEventFieldsAndStaysV3()
        {
            const string preEventV3Json =
                "{\n  \"schemaVersion\": 3,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 12345,\n    \"followers\": 137,\n    \"cash\": 342,\n    \"energy\": -1,\n    \"nextPostIndex\": 2,\n    \"clockTotalTicks\": 41,\n    \"ownedGearIds\": [\"mic_t1\", \"ringlight_t1\"],\n    \"recentTopicIds\": [\"fitness\", \"gaming\", \"gaming\"],\n    \"posts\": [\n      {\n        \"postIndex\": 0,\n        \"topicId\": \"gaming\",\n        \"creativity\": 7,\n        \"freshness\": 10,\n        \"visuals\": 6,\n        \"scoreSum\": 23,\n        \"rngFactor\": 0.9612345678901234,\n        \"publishTickAbsolute\": 12,\n        \"totalLikesTarget\": 412,\n        \"dailyLikes\": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],\n        \"likesSoFar\": 296,\n        \"followersGained\": 22,\n        \"pendingFollowerFraction\": 0.42187500000000011,\n        \"cashEarned\": 18,\n        \"pendingCashMicros\": 658500,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"daysCompleted\": 3\n      },\n      {\n        \"postIndex\": 1,\n        \"topicId\": \"fitness\",\n        \"creativity\": 6,\n        \"freshness\": 6,\n        \"visuals\": 8,\n        \"scoreSum\": 20,\n        \"rngFactor\": 1.045321098765432,\n        \"publishTickAbsolute\": 33,\n        \"totalLikesTarget\": 158,\n        \"dailyLikes\": [33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1],\n        \"likesSoFar\": 33,\n        \"followersGained\": 3,\n        \"pendingFollowerFraction\": 0.79999999999999993,\n        \"cashEarned\": 2,\n        \"pendingCashMicros\": 123456,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"daysCompleted\": 1\n      }\n    ]\n  }\n}";

            var store = new InMemorySaveFileStore();
            store.SeedContents(preEventV3Json);
            var service = new SaveService(store);
            BalanceConfig cfg = BalanceConfig.Default();

            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(3, result.LoadedFromVersion);
            Assert.AreEqual(SaveService.CurrentSchemaVersion, result.State.SchemaVersion);
            Assert.AreEqual("", result.State.PendingEventId);
            Assert.AreEqual(GameState.EventTickNever, result.State.LastEventTick);
            Assert.AreEqual(0, result.State.NextPostReachBonusPercent);
            Assert.AreEqual(0, result.State.RecentEventIds.Count);
            foreach (ContentPiece p in result.State.Posts) Assert.AreEqual(0, p.BoostBonusPercent);

            ContentPiece p0Rng = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(0.9612345678901234, p0Rng.RngFactor);
            Assert.AreEqual(137, result.State.Followers);
            Assert.AreEqual(342, result.State.Cash);
        }

        // SPEC-events.md §10 test 29: Load_BadEventState_IsRepairedWithWarnings.
        [Test]
        public void Load_BadEventState_IsRepairedWithWarnings()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildCanonicalState();
            state.PendingEventId = "evt_ghost";
            state.NextPostReachBonusPercent = 500;
            state.LastEventTick = -7;
            var recent = new List<string>();
            for (int i = 0; i < 20; i++) recent.Add($"evt_{i}");
            state.RecentEventIds = recent;

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null, null, new List<string> { "evt_0" });

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual("", result.State.PendingEventId);
            CollectionAssert.Contains(result.Warnings, "unknown-event-id:evt_ghost");
            Assert.AreEqual(100, result.State.NextPostReachBonusPercent);
            CollectionAssert.Contains(result.Warnings, "next-post-boost-clamped:500->100");
            Assert.AreEqual(16, result.State.RecentEventIds.Count);
            CollectionAssert.Contains(result.Warnings, "recent-events-trimmed:20->16");
            Assert.AreEqual(GameState.EventTickNever, result.State.LastEventTick);
            CollectionAssert.Contains(result.Warnings, "last-event-tick-repaired");
        }

        // SPEC-content-identity.md §8 test 22: SoftRepair_BadUsernameAndTick.
        [Test]
        public void SoftRepair_BadUsernameAndTick()
        {
            BalanceConfig cfg = BalanceConfig.Default();

            // A structurally-invalid username ('-' is not a legal char) -> repaired.
            GameState badUsername = BuildCanonicalState();
            badUsername.Username = "-bad-";
            var storeA = new InMemorySaveFileStore();
            new SaveService(storeA).Save(badUsername, cfg);
            LoadResult resultA = new SaveService(storeA).Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, resultA.Outcome);
            Assert.AreEqual("creator", resultA.State.Username);
            CollectionAssert.Contains(resultA.Warnings, "username-repaired");

            // A corrupt cooldown timestamp -> repaired to -1.
            GameState badTick = BuildCanonicalState();
            badTick.LastUsernameChangeTick = -7;
            var storeB = new InMemorySaveFileStore();
            new SaveService(storeB).Save(badTick, cfg);
            LoadResult resultB = new SaveService(storeB).Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, resultB.Outcome);
            Assert.AreEqual(-1, resultB.State.LastUsernameChangeTick);
            CollectionAssert.Contains(resultB.Warnings, "last-username-change-repaired");

            // A blocklisted-but-structurally-valid stored name is kept verbatim, no
            // warning -- the blocklist is input-time only, never re-run on load.
            GameState blocklistedButValid = BuildCanonicalState();
            blocklistedButValid.Username = "shitlord";
            var storeC = new InMemorySaveFileStore();
            new SaveService(storeC).Save(blocklistedButValid, cfg);
            LoadResult resultC = new SaveService(storeC).Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, resultC.Outcome);
            Assert.AreEqual("shitlord", resultC.State.Username);
            CollectionAssert.DoesNotContain(resultC.Warnings, "username-repaired");
        }

        // SPEC-content-mastery.md §10 test 22: SoftRepair_MasteryAndPivot -- S25 (xp -5 ->
        // 0 + warning), S26 (duplicate topic -> larger kept + warning), S27 (-7 -> -1 +
        // warning); an unknown topicId is kept verbatim with no warning and yields tier 0.
        // A hand-authored v5 payload is used (not a Save() round-trip) because the codec
        // SKIPS Xp<=0 entries on write -- the only way to exercise the S25/S26 read-side
        // repair is to feed it malformed JSON directly.
        [Test]
        public void SoftRepair_MasteryAndPivot()
        {
            const string v5Fixture =
                "{\n  \"schemaVersion\": 5,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 1,\n    \"followers\": 100,\n    \"cash\": 0,\n    \"energy\": -1,\n    \"nextPostIndex\": 0,\n    \"clockTotalTicks\": 0,\n    \"pendingEventId\": \"\",\n    \"lastEventTick\": -1,\n    \"nextPostReachBonusPercent\": 0,\n    \"pendingMilestoneId\": \"\",\n    \"username\": \"creator\",\n    \"lastUsernameChangeTick\": -1,\n    \"lastPivotAnnounceTick\": -7,\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"recentEventIds\": [],\n    \"recentCardIds\": [],\n    \"claimedMilestoneIds\": [],\n    \"masteryXp\": [\n      { \"topicId\": \"gaming\", \"xp\": -5 },\n      { \"topicId\": \"cooking\", \"xp\": 100 },\n      { \"topicId\": \"cooking\", \"xp\": 300 },\n      { \"topicId\": \"unknown_topic_xyz\", \"xp\": 50 }\n    ],\n    \"posts\": []\n  }\n}";

            var store = new InMemorySaveFileStore();
            store.SeedContents(v5Fixture);
            var service = new SaveService(store);
            BalanceConfig cfg = BalanceConfig.Default();

            LoadResult result = service.Load(cfg, new[] { "gaming", "cooking" });

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            CollectionAssert.Contains(result.Warnings, "mastery-xp-repaired");
            CollectionAssert.Contains(result.Warnings, "duplicate-mastery-topic:cooking");
            CollectionAssert.Contains(result.Warnings, "pivot-tick-repaired");
            Assert.AreEqual(-1, result.State.LastPivotAnnounceTick);

            Assert.AreEqual(3, result.State.TopicMasteries.Count);
            TopicMastery gaming = result.State.TopicMasteries.Find(t => t.TopicId == "gaming");
            TopicMastery cooking = result.State.TopicMasteries.Find(t => t.TopicId == "cooking");
            TopicMastery unknown = result.State.TopicMasteries.Find(t => t.TopicId == "unknown_topic_xyz");
            Assert.AreEqual(0, gaming.Xp);
            Assert.AreEqual(300, cooking.Xp); // larger of 100/300 kept
            Assert.IsNotNull(unknown);
            Assert.AreEqual(50, unknown.Xp); // kept verbatim, inert

            foreach (string w in result.Warnings)
            {
                StringAssert.DoesNotContain("unknown_topic_xyz", w);
            }

            var mastery = new MasteryService(result.State, new GameClock(32.0, 8), MasteryConfig.Default(), new List<string> { "gaming", "cooking" });
            Assert.AreEqual(0, mastery.TierFor("unknown_topic_xyz"));
        }
    }
}
