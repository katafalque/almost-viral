using System.Collections.Generic;
using Game.Core;
using Game.Core.Saves;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    public class SaveCorruptionTests
    {
        private static ContentPiece MakePost(int postIndex, string topicId)
        {
            return new ContentPiece
            {
                PostIndex = postIndex,
                TopicId = topicId,
                Creativity = 7,
                Freshness = 10,
                Visuals = 6,
                ScoreSum = 23,
                RngFactor = 0.96,
                PublishTickAbsolute = 0,
                TotalLikesTarget = 412,
                DailyLikes = new[] { 87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2 },
                LikesSoFar = 0,
                FollowersGained = 0,
                PendingFollowerFraction = 0.0,
                DaysCompleted = 0,
            };
        }

        private static string WriteFixture(GameState state)
        {
            var env = new SaveEnvelope { SchemaVersion = 1, SavedAtUnixMs = 0, TicksPerGameDay = 8, State = state };
            return JsonWriter.Write(SaveCodec.Write(env), pretty: true);
        }

        // Spec test 8: Load_CorruptJson_BacksUpAndReportsRecovery.
        [Test]
        public void Load_CorruptJson_BacksUpAndReportsRecovery()
        {
            const string truncated = "{\"schemaVersion\":1,\"state\":{\"seed\":";
            var store = new InMemorySaveFileStore();
            store.SeedContents(truncated);
            var service = new SaveService(store);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.RecoveredFromCorruption, result.Outcome);
            Assert.IsNull(result.State);
            Assert.IsNotNull(result.BackupPath);
            StringAssert.StartsWith("parse:", result.FailureDetail);
            Assert.IsFalse(store.Exists());
            Assert.AreEqual(truncated, store.BackupContents);
        }

        private sealed class SpyMigration : ISaveMigration
        {
            public int FromVersion { get; }
            public bool WasCalled { get; private set; }

            public SpyMigration(int fromVersion) => FromVersion = fromVersion;

            public JsonValue Migrate(JsonValue root)
            {
                WasCalled = true;
                return root;
            }
        }

        // Spec test 9: Load_FutureVersion_BacksUpAndStartsFresh.
        [Test]
        public void Load_FutureVersion_BacksUpAndStartsFresh()
        {
            var state = new GameState
            {
                Seed = 1,
                Followers = 0,
                NextPostIndex = 0,
                ClockTotalTicks = 0,
                RecentTopicIds = new List<string>(),
                Posts = new List<ContentPiece>(),
            };
            var env = new SaveEnvelope { SchemaVersion = 99, SavedAtUnixMs = 0, TicksPerGameDay = 8, State = state };
            string text = JsonWriter.Write(SaveCodec.Write(env), pretty: true);

            var store = new InMemorySaveFileStore();
            store.SeedContents(text);

            var spyMigration = new SpyMigration(0);
            var service = new SaveService(store, migrations: new List<ISaveMigration> { spyMigration });

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.RecoveredFromFutureVersion, result.Outcome);
            Assert.IsNull(result.State);
            Assert.AreEqual(99, result.LoadedFromVersion);
            Assert.IsNotNull(result.BackupPath);
            StringAssert.Contains("99", result.FailureDetail);
            Assert.IsFalse(spyMigration.WasCalled);
        }

        // Spec test 13: Load_DuplicatePostIndex_IsCorruption.
        [Test]
        public void Load_DuplicatePostIndex_IsCorruption()
        {
            var state = new GameState
            {
                Seed = 1,
                Followers = 0,
                NextPostIndex = 2,
                ClockTotalTicks = 41,
                RecentTopicIds = new List<string>(),
                Posts = new List<ContentPiece> { MakePost(0, "gaming"), MakePost(0, "fitness") },
            };
            string text = WriteFixture(state);

            var store = new InMemorySaveFileStore();
            store.SeedContents(text);
            var service = new SaveService(store);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.RecoveredFromCorruption, result.Outcome);
            StringAssert.Contains("invalid", result.FailureDetail);
            StringAssert.Contains("postIndex", result.FailureDetail);
            Assert.IsNotNull(result.BackupPath);
        }

        // Spec test 14: Load_DailyLikesShorterThanLifetime_IsCorruption.
        [Test]
        public void Load_DailyLikesShorterThanLifetime_IsCorruption()
        {
            ContentPiece post = MakePost(0, "gaming");
            post.DailyLikes = new[] { 87, 111, 68, 45, 31, 21, 15, 11, 7, 5 }; // truncated to 10, cfg wants 14

            var state = new GameState
            {
                Seed = 1,
                Followers = 0,
                NextPostIndex = 1,
                ClockTotalTicks = 0,
                RecentTopicIds = new List<string>(),
                Posts = new List<ContentPiece> { post },
            };
            string text = WriteFixture(state);

            var store = new InMemorySaveFileStore();
            store.SeedContents(text);
            var service = new SaveService(store);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.RecoveredFromCorruption, result.Outcome);
            StringAssert.Contains("dailyLikes", result.FailureDetail);
            Assert.IsNotNull(result.BackupPath);
        }

        // Spec test 16: Load_NeverThrows_ForAnyGarbageInput.
        [TestCase("")]
        [TestCase("null")]
        [TestCase("[1,2,3]")]
        [TestCase("{}")]
        [TestCase(" binary")]
        [TestCase("{\"schemaVersion\":\"one\",\"state\":{}}")]
        public void Load_NeverThrows_ForAnyGarbageInput(string garbage)
        {
            var store = new InMemorySaveFileStore();
            store.SeedContents(garbage);
            var service = new SaveService(store);

            LoadResult result = null;
            Assert.DoesNotThrow(() => result = service.Load(BalanceConfig.Default(), null));

            Assert.AreNotEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.IsTrue(
                result.Outcome == SaveLoadOutcome.RecoveredFromCorruption ||
                result.Outcome == SaveLoadOutcome.NoSaveFound);
        }
    }
}
