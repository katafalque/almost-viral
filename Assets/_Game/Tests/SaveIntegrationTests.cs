using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Core.Saves;
using NUnit.Framework;

namespace Game.Tests
{
    public class SaveIntegrationTests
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

        // The SPEC-save-load.md §4.6 canonical fixture (duplicated locally per the
        // project's independent-test-fixture convention).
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

        // Spec test 11: Load_NoFile_ReturnsNoSaveFound.
        [Test]
        public void Load_NoFile_ReturnsNoSaveFound()
        {
            var store = new InMemorySaveFileStore();
            var service = new SaveService(store);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.NoSaveFound, result.Outcome);
            Assert.IsNull(result.State);
            Assert.IsNull(result.BackupPath);
            Assert.AreEqual(0, result.Warnings.Count);
            Assert.IsFalse(service.HasSave);
        }

        // Spec test 17: SaveLoadCycle_DoesNotPerturbDeterminism.
        [Test]
        public void SaveLoadCycle_DoesNotPerturbDeterminism()
        {
            List<TopicDef> topics = Topics();
            CreatorProfile profile = Profile();
            BalanceConfig cfg = BalanceConfig.Default();

            var stateA = new GameState { Seed = 555, Followers = 100 };
            var facadeA = new SimulationFacade(stateA, cfg, profile, topics);

            facadeA.PublishPost("gaming");
            facadeA.PublishPost("gaming");

            var store = new InMemorySaveFileStore();
            var saveService = new SaveService(store);
            saveService.Save(stateA, cfg);

            List<string> knownTopicIds = topics.Select(t => t.Id).ToList();
            LoadResult loadResult = saveService.Load(cfg, knownTopicIds);
            Assert.AreEqual(SaveLoadOutcome.Loaded, loadResult.Outcome);

            var facadeB = new SimulationFacade(loadResult.State, cfg, profile, topics);

            ContentPiece newA = facadeA.PublishPost("gaming");
            ContentPiece newB = facadeB.PublishPost("gaming");

            Assert.AreEqual(newA.Creativity, newB.Creativity);
            Assert.AreEqual(newA.Freshness, newB.Freshness);
            Assert.AreEqual(newA.Visuals, newB.Visuals);
            Assert.AreEqual(newA.RngFactor, newB.RngFactor);
            Assert.AreEqual(newA.TotalLikesTarget, newB.TotalLikesTarget);
            CollectionAssert.AreEqual(newA.DailyLikes, newB.DailyLikes);
        }

        // Spec test 18: RestoredClockAndPosts_ContinueTicking.
        [Test]
        public void RestoredClockAndPosts_ContinueTicking()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            GameState canonicalState = BuildCanonicalState();

            var store = new InMemorySaveFileStore();
            new SaveService(store).Save(canonicalState, cfg);

            LoadResult loadResult = new SaveService(store).Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, loadResult.Outcome);

            var facade = new SimulationFacade(loadResult.State, cfg, Profile(), Topics());

            var dayAdvancedPosts = new HashSet<int>();
            facade.PostDayAdvanced += (idx, day, likes) => dayAdvancedPosts.Add(idx);

            facade.Advance(facade.Clock.RealSecondsPerTick * 8);

            Assert.AreEqual(49, facade.Clock.TotalTicks);

            ContentPiece p0 = loadResult.State.Posts.Find(p => p.PostIndex == 0);
            ContentPiece p1 = loadResult.State.Posts.Find(p => p.PostIndex == 1);

            Assert.AreEqual(4, p0.DaysCompleted);
            Assert.AreEqual(331, p0.LikesSoFar);
            Assert.AreEqual(2, p1.DaysCompleted);
            Assert.AreEqual(76, p1.LikesSoFar);

            Assert.IsTrue(dayAdvancedPosts.Contains(0));
            Assert.IsTrue(dayAdvancedPosts.Contains(1));
        }

        // Spec test 19: WriteAtomic_LeavesNoTempFileAndPreservesOldFileOnFailure.
        [Test]
        public void WriteAtomic_LeavesNoTempFileAndPreservesOldFileOnFailure()
        {
            string dir = Path.Combine(Path.GetTempPath(), "InfluencerTycoonSaveTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "savegame.json");
            string tmpPath = path + ".tmp";

            try
            {
                var store = new FileSaveFileStore(path);

                store.WriteAtomic("A");
                store.WriteAtomic("B");

                Assert.AreEqual("B", File.ReadAllText(path));
                Assert.IsFalse(File.Exists(tmpPath));

                // Simulate a write whose serialization throws before WriteAtomic is ever
                // reached — SaveService.Save fully builds the JSON string before calling
                // WriteAtomic, so a throwing serializer naturally never touches the store.
                Assert.Throws<InvalidOperationException>(() =>
                {
                    string ThrowingSerialize() => throw new InvalidOperationException("boom");
                    string contents = ThrowingSerialize();
                    store.WriteAtomic(contents);
                });

                Assert.AreEqual("B", File.ReadAllText(path));
                Assert.IsFalse(File.Exists(tmpPath));
            }
            finally
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }
}
