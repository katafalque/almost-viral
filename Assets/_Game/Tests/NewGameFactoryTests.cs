using System.Collections.Generic;
using Game.Core;
using Game.Core.Saves;
using Game.Presentation;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-title-screen.md §9 NewGameFactoryTests (T10-T12).
    public class NewGameFactoryTests
    {
        private static ContentPiece MakeValidPost(int postIndex, BalanceConfig cfg)
        {
            var dailyLikes = new int[cfg.PostLifetimeDays];
            for (int i = 0; i < dailyLikes.Length; i++) dailyLikes[i] = 10;

            return new ContentPiece
            {
                PostIndex = postIndex,
                TopicId = "gaming",
                Creativity = 5,
                Freshness = 5,
                Visuals = 5,
                DailyLikes = dailyLikes,
                LikesSoFar = 20,
                DaysCompleted = 2,
            };
        }

        [Test]
        public void CreateFreshState_IsPristine()
        {
            var profile = new CreatorProfile { StartingFollowers = 100 };

            GameState state = NewGameFactory.CreateFreshState(12345, profile);

            Assert.AreEqual(12345, state.Seed);
            Assert.AreEqual(100, state.Followers);
            Assert.AreEqual(0, state.NextPostIndex);
            Assert.AreEqual(0, state.ClockTotalTicks);
            Assert.AreEqual(0, state.Posts.Count);
            Assert.AreEqual(0, state.RecentTopicIds.Count);
            Assert.AreEqual(SaveService.CurrentSchemaVersion, state.SchemaVersion);
        }

        [Test]
        public void NewGameOverwrite_ProducesLoadableFreshSave_AndNoBackup()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            var profile = new CreatorProfile { StartingFollowers = 100 };
            var knownTopicIds = new List<string> { "gaming" };

            var populated = new GameState
            {
                Seed = 999,
                Followers = 500,
                NextPostIndex = 3,
                ClockTotalTicks = 100,
                Posts = new List<ContentPiece>
                {
                    MakeValidPost(0, cfg),
                    MakeValidPost(1, cfg),
                    MakeValidPost(2, cfg),
                },
            };
            service.Save(populated, cfg);

            GameState fresh = NewGameFactory.CreateFreshState(12345, profile);
            service.Save(fresh, cfg);

            LoadResult result = service.Load(cfg, knownTopicIds);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(0, result.State.Posts.Count);
            Assert.AreEqual(100, result.State.Followers);
            Assert.AreEqual(0, result.State.ClockTotalTicks);
            Assert.IsFalse(store.HasBackup);
        }

        // SPEC-content-identity.md §8 test 19: FreshState_Defaults.
        [Test]
        public void FreshState_Defaults()
        {
            var profile = new CreatorProfile { StartingFollowers = 100 };
            EconomyConfig eco = EconomyConfig.Default();

            GameState threeArg = NewGameFactory.CreateFreshState(12345, profile, eco);
            Assert.AreEqual("creator", threeArg.Username);
            Assert.AreEqual(-1, threeArg.LastUsernameChangeTick);

            GameState fourArg = NewGameFactory.CreateFreshState(12345, profile, eco, "mia");
            Assert.AreEqual("mia", fourArg.Username);
            // First-run set does NOT start the cooldown.
            Assert.AreEqual(-1, fourArg.LastUsernameChangeTick);
        }

        [Test]
        public void NewGameOverwrite_HasSaveRemainsTrue()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            var profile = new CreatorProfile { StartingFollowers = 100 };

            var populated = new GameState
            {
                Seed = 999,
                Followers = 500,
                NextPostIndex = 3,
                ClockTotalTicks = 100,
                Posts = new List<ContentPiece>
                {
                    MakeValidPost(0, cfg),
                    MakeValidPost(1, cfg),
                    MakeValidPost(2, cfg),
                },
            };
            service.Save(populated, cfg);

            GameState fresh = NewGameFactory.CreateFreshState(12345, profile);
            service.Save(fresh, cfg);

            Assert.IsTrue(service.HasSave);
        }
    }
}
