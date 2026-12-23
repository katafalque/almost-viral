using System.Collections.Generic;
using Game.Core;
using Game.Core.Saves;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-milestones.md §9 tests 19-24 (test 18 is the SaveRoundTripTests.
    // Save_ProducesExpectedJsonText edit authorized by §6.6 item 1; test 20's full
    // v0->v4 chain lives here since SaveMigrationTests' V0Fixture is private to that
    // class — a self-contained minimal v0 fixture is used instead).
    public class MilestoneSaveTests
    {
        private static GameState BuildMinimalState()
        {
            return new GameState
            {
                Seed = 1,
                Followers = 10,
                Posts = new List<ContentPiece>(),
            };
        }

        // Spec test 19: Load_MigratesV3ToV4.
        [Test]
        public void Load_MigratesV3ToV4()
        {
            const string v3Json =
                "{\n  \"schemaVersion\": 3,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 12345,\n    \"followers\": 137,\n    \"cash\": 342,\n    \"energy\": -1,\n    \"nextPostIndex\": 0,\n    \"clockTotalTicks\": 0,\n    \"pendingEventId\": \"\",\n    \"lastEventTick\": -1,\n    \"nextPostReachBonusPercent\": 0,\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"recentEventIds\": [],\n    \"posts\": []\n  }\n}";

            var store = new InMemorySaveFileStore();
            store.SeedContents(v3Json);
            var service = new SaveService(store);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(3, result.LoadedFromVersion);
            Assert.AreEqual(SaveService.CurrentSchemaVersion, result.State.SchemaVersion);
            Assert.AreEqual(0, result.State.ClaimedMilestoneIds.Count);
            Assert.AreEqual("", result.State.PendingMilestoneId);
        }

        // Spec test 20: Load_MigratesV0ToV4_FullChain.
        [Test]
        public void Load_MigratesV0ToV4_FullChain()
        {
            const string v0Json = @"
{
  ""seed"": 1,
  ""followers"": 10,
  ""nextPostIndex"": 1,
  ""clockTotalTicks"": 5,
  ""posts"": [
    {
      ""postIndex"": 0,
      ""topic"": ""gaming"",
      ""creativity"": 7,
      ""freshness"": 10,
      ""visuals"": 6,
      ""scoreSum"": 23,
      ""rngFactor"": 0.96,
      ""publishTickAbsolute"": 0,
      ""totalLikesTarget"": 412,
      ""dailyLikes"": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],
      ""likesSoFar"": 0,
      ""followersGained"": 0,
      ""daysCompleted"": 0
    }
  ]
}";
            var store = new InMemorySaveFileStore();
            store.SeedContents(v0Json);
            var service = new SaveService(store);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(0, result.LoadedFromVersion);
            Assert.AreEqual(SaveService.CurrentSchemaVersion, result.State.SchemaVersion);
            Assert.AreEqual(0, result.State.Cash);
            Assert.AreEqual(0, result.State.OwnedGearIds.Count);
            Assert.AreEqual(0, result.State.ClaimedMilestoneIds.Count);
        }

        // Spec test 21: Load_MissingClaimedMilestoneIdsAtV4_IsCorruption.
        [Test]
        public void Load_MissingClaimedMilestoneIdsAtV4_IsCorruption()
        {
            const string v4MissingKey =
                "{\n  \"schemaVersion\": 4,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 12345,\n    \"followers\": 137,\n    \"cash\": 342,\n    \"energy\": -1,\n    \"nextPostIndex\": 0,\n    \"clockTotalTicks\": 0,\n    \"pendingEventId\": \"\",\n    \"lastEventTick\": -1,\n    \"nextPostReachBonusPercent\": 0,\n    \"pendingMilestoneId\": \"\",\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"recentEventIds\": [],\n    \"posts\": []\n  }\n}";

            var store = new InMemorySaveFileStore();
            store.SeedContents(v4MissingKey);
            var service = new SaveService(store);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.RecoveredFromCorruption, result.Outcome);
            Assert.IsNotNull(result.BackupPath);
        }

        // Spec test 22: Load_DuplicateClaimedMilestoneId_DedupesAndWarns.
        [Test]
        public void Load_DuplicateClaimedMilestoneId_DedupesAndWarns()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildMinimalState();
            state.ClaimedMilestoneIds = new List<string> { "ms_1k", "ms_1k" };

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            CollectionAssert.AreEqual(new[] { "ms_1k" }, result.State.ClaimedMilestoneIds);
            CollectionAssert.Contains(result.Warnings, "duplicate-milestone-id:ms_1k");
        }

        // Spec test 23: Load_UnknownClaimedMilestoneId_KeptAndWarns.
        [Test]
        public void Load_UnknownClaimedMilestoneId_KeptAndWarns()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildMinimalState();
            state.ClaimedMilestoneIds = new List<string> { "ms_ghost" };

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null, null, null, new[] { "ms_1k" });

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            CollectionAssert.AreEqual(new[] { "ms_ghost" }, result.State.ClaimedMilestoneIds);
            CollectionAssert.Contains(result.Warnings, "unknown-milestone-id:ms_ghost");
        }

        // Spec test 24 (a): unknown pending -> cleared + warned.
        [Test]
        public void Load_PendingRepairs_UnknownPendingIsCleared()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildMinimalState();
            state.PendingMilestoneId = "ms_ghost";

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null, null, null, new[] { "ms_1k" });

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual("", result.State.PendingMilestoneId);
            CollectionAssert.Contains(result.Warnings, "unknown-pending-milestone-id:ms_ghost");
        }

        // Spec test 24 (b): pending ms_1k with claims [] -> claims become [ms_1k] + warned.
        [Test]
        public void Load_PendingRepairs_PendingNotClaimedIsAddedToClaimed()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState state = BuildMinimalState();
            state.PendingMilestoneId = "ms_1k";
            state.ClaimedMilestoneIds = new List<string>();

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(state, cfg);
            var service = new SaveService(store);

            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            CollectionAssert.AreEqual(new[] { "ms_1k" }, result.State.ClaimedMilestoneIds);
            CollectionAssert.Contains(result.Warnings, "pending-milestone-not-claimed:ms_1k");
        }
    }
}
