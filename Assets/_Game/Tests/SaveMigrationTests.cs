using Game.Core;
using Game.Core.Saves;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    public class SaveMigrationTests
    {
        // SPEC-save-load.md §4.7's fabricated v0 fixture, authored as a const string per
        // §11 step 6. v0 = pre-versioning shape: no envelope, no schemaVersion, "topic"
        // instead of "topicId", inline "tickLikes" (112 literal zeros — the migration
        // discards them so the "was it really discarded?" assertion is unambiguous),
        // no "recentTopicIds", no "pendingFollowerFraction". Posts are stored out of
        // order (postIndex 1 before 0) to prove the history reconstruction sorts.
        private const string ZerosTickLikes =
            "0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0";

        private const string V0Fixture = @"
{
  ""seed"": 777,
  ""followers"": 90,
  ""nextPostIndex"": 2,
  ""clockTotalTicks"": 20,
  ""posts"": [
    {
      ""postIndex"": 1,
      ""topic"": ""cooking"",
      ""creativity"": 5,
      ""freshness"": 9,
      ""visuals"": 5,
      ""scoreSum"": 19,
      ""rngFactor"": 1.0,
      ""publishTickAbsolute"": 12,
      ""totalLikesTarget"": 158,
      ""dailyLikes"": [33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1],
      ""tickLikes"": [" + ZerosTickLikes + @"],
      ""likesSoFar"": 33,
      ""followersGained"": 2,
      ""daysCompleted"": 1
    },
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
      ""tickLikes"": [" + ZerosTickLikes + @"],
      ""likesSoFar"": 405,
      ""followersGained"": 30,
      ""daysCompleted"": 14
    }
  ]
}";

        // A minimal v0-shaped single-post payload with no schemaVersion key, for test 7.
        private const string V0SinglePostFixture = @"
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

        private static LoadResult LoadFixture(string fixtureText)
        {
            var store = new InMemorySaveFileStore();
            store.SeedContents(fixtureText);
            var service = new SaveService(store);
            return service.Load(BalanceConfig.Default(), null);
        }

        // SPEC-money-gear.md §5.5: the SPEC-save-load.md §4.6 v1 payload verbatim —
        // the same fixture SaveRoundTripTests.Save_ProducesExpectedJsonText asserted
        // before this spec's edit (no cash/ownedGearIds/cashEarned/pendingCashMicros).
        private const string V1Fixture =
            "{\n  \"schemaVersion\": 1,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 12345,\n    \"followers\": 137,\n    \"nextPostIndex\": 2,\n    \"clockTotalTicks\": 41,\n    \"recentTopicIds\": [\"fitness\", \"gaming\", \"gaming\"],\n    \"posts\": [\n      {\n        \"postIndex\": 0,\n        \"topicId\": \"gaming\",\n        \"creativity\": 7,\n        \"freshness\": 10,\n        \"visuals\": 6,\n        \"scoreSum\": 23,\n        \"rngFactor\": 0.9612345678901234,\n        \"publishTickAbsolute\": 12,\n        \"totalLikesTarget\": 412,\n        \"dailyLikes\": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],\n        \"likesSoFar\": 296,\n        \"followersGained\": 22,\n        \"pendingFollowerFraction\": 0.42187500000000011,\n        \"daysCompleted\": 3\n      },\n      {\n        \"postIndex\": 1,\n        \"topicId\": \"fitness\",\n        \"creativity\": 6,\n        \"freshness\": 6,\n        \"visuals\": 8,\n        \"scoreSum\": 20,\n        \"rngFactor\": 1.045321098765432,\n        \"publishTickAbsolute\": 33,\n        \"totalLikesTarget\": 158,\n        \"dailyLikes\": [33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1],\n        \"likesSoFar\": 33,\n        \"followersGained\": 3,\n        \"pendingFollowerFraction\": 0.79999999999999993,\n        \"daysCompleted\": 1\n      }\n    ]\n  }\n}";

        // Spec test 21: Load_MigratesV1PayloadToCurrentVersion.
        // SPEC-energy.md §6.6 item 2 (historical): renamed from …ToV2 (the chain now
        // runs v1->v2->v3->v4->v5->v6). SPEC-economy-time.md §3.1 (NOT covered by
        // §11.3-11.5's enumerated list -- flagged as a finding): the v3-Energy-sentinel
        // assertion this item added is dropped along with GameState.Energy/EnergyUnset;
        // the chain still passes through a v3 node with "energy": -1 internally
        // (MigrationV2ToV3 is unchanged), it just isn't a bound field any more by v6.
        [Test]
        public void Load_MigratesV1PayloadToCurrentVersion()
        {
            LoadResult result = LoadFixture(V1Fixture);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(1, result.LoadedFromVersion);
            Assert.AreEqual(SaveService.CurrentSchemaVersion, result.State.SchemaVersion);
            Assert.AreEqual(0, result.State.Cash);
            Assert.AreEqual(0, result.State.OwnedGearIds.Count);

            Assert.AreEqual(12345, result.State.Seed);
            Assert.AreEqual(137, result.State.Followers);
            Assert.AreEqual(2, result.State.NextPostIndex);
            Assert.AreEqual(41, result.State.ClockTotalTicks);
            CollectionAssert.AreEqual(new[] { "fitness", "gaming", "gaming" }, result.State.RecentTopicIds);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            ContentPiece p1 = result.State.Posts.Find(p => p.PostIndex == 1);

            Assert.AreEqual(0, p0.CashEarned);
            Assert.AreEqual(0, p0.PendingCashMicros);
            Assert.AreEqual(0, p1.CashEarned);
            Assert.AreEqual(0, p1.PendingCashMicros);

            Assert.AreEqual("gaming", p0.TopicId);
            Assert.AreEqual(7, p0.Creativity);
            Assert.AreEqual(10, p0.Freshness);
            Assert.AreEqual(6, p0.Visuals);
            Assert.AreEqual(23, p0.ScoreSum);
            Assert.AreEqual(0.9612345678901234, p0.RngFactor);
            Assert.AreEqual(12, p0.PublishTickAbsolute);
            Assert.AreEqual(412, p0.TotalLikesTarget);
            CollectionAssert.AreEqual(new[] { 87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2 }, p0.DailyLikes);
            Assert.AreEqual(296, p0.LikesSoFar);
            Assert.AreEqual(22, p0.FollowersGained);
            Assert.AreEqual(0.42187500000000011, p0.PendingFollowerFraction);
            Assert.AreEqual(3, p0.DaysCompleted);

            Assert.AreEqual("fitness", p1.TopicId);
            Assert.AreEqual(6, p1.Creativity);
            Assert.AreEqual(6, p1.Freshness);
            Assert.AreEqual(8, p1.Visuals);
            Assert.AreEqual(20, p1.ScoreSum);
            Assert.AreEqual(1.045321098765432, p1.RngFactor);
            Assert.AreEqual(33, p1.PublishTickAbsolute);
            Assert.AreEqual(158, p1.TotalLikesTarget);
            CollectionAssert.AreEqual(new[] { 33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1 }, p1.DailyLikes);
            Assert.AreEqual(33, p1.LikesSoFar);
            Assert.AreEqual(3, p1.FollowersGained);
            Assert.AreEqual(0.79999999999999993, p1.PendingFollowerFraction);
            Assert.AreEqual(1, p1.DaysCompleted);
        }

        // Spec test 5: Load_MigratesVersionZeroPayloadToVersionOne.
        // SPEC-money-gear.md §5.6: renamed to …ToCurrentVersion — the migration chain
        // now runs v0->v1->v2->v3 (SPEC-energy.md §6.6 item 3), so the final
        // SchemaVersion is CurrentSchemaVersion (3).
        [Test]
        public void Load_MigratesVersionZeroPayloadToCurrentVersion()
        {
            LoadResult result = LoadFixture(V0Fixture);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(0, result.LoadedFromVersion);
            Assert.AreEqual(SaveService.CurrentSchemaVersion, result.State.SchemaVersion);
            Assert.AreEqual(777, result.State.Seed);
            Assert.AreEqual(90, result.State.Followers);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            ContentPiece p1 = result.State.Posts.Find(p => p.PostIndex == 1);
            Assert.AreEqual("gaming", p0.TopicId);
            Assert.AreEqual("cooking", p1.TopicId);

            CollectionAssert.AreEqual(new[] { "cooking", "gaming" }, result.State.RecentTopicIds);

            Assert.AreEqual(0.0, p0.PendingFollowerFraction);
            Assert.AreEqual(0.0, p1.PendingFollowerFraction);
        }

        // Spec test 6: Migration_DiscardsInlineTickLikesAndRecomputes.
        [Test]
        public void Migration_DiscardsInlineTickLikesAndRecomputes()
        {
            LoadResult result = LoadFixture(V0Fixture);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.IsFalse(System.Array.TrueForAll(p0.TickLikes, v => v == 0), "TickLikes should not be all zeros after recompute.");
            CollectionAssert.AreEqual(LikeCurve.SplitTicks(p0.DailyLikes, 8), p0.TickLikes);
            Assert.AreEqual(11, p0.TickLikes[0]);
        }

        // Spec test 7: Load_MissingSchemaVersion_TreatedAsVersionZero.
        [Test]
        public void Load_MissingSchemaVersion_TreatedAsVersionZero()
        {
            LoadResult result = LoadFixture(V0SinglePostFixture);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(0, result.LoadedFromVersion);
            Assert.IsNull(result.BackupPath);
        }

        // SPEC-content-identity.md §8 test 20: Migration_V4ToV5_AddsUsernameDefaults.
        // The pre-Spec-A v4 canonical fixture, verbatim (no username keys).
        private const string V4Fixture =
            "{\n  \"schemaVersion\": 4,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 12345,\n    \"followers\": 137,\n    \"cash\": 342,\n    \"energy\": -1,\n    \"nextPostIndex\": 2,\n    \"clockTotalTicks\": 41,\n    \"pendingEventId\": \"\",\n    \"lastEventTick\": -1,\n    \"nextPostReachBonusPercent\": 0,\n    \"pendingMilestoneId\": \"\",\n    \"ownedGearIds\": [\"mic_t1\", \"ringlight_t1\"],\n    \"recentTopicIds\": [\"fitness\", \"gaming\", \"gaming\"],\n    \"recentEventIds\": [],\n    \"claimedMilestoneIds\": [],\n    \"posts\": [\n      {\n        \"postIndex\": 0,\n        \"topicId\": \"gaming\",\n        \"creativity\": 7,\n        \"freshness\": 10,\n        \"visuals\": 6,\n        \"scoreSum\": 23,\n        \"rngFactor\": 0.9612345678901234,\n        \"publishTickAbsolute\": 12,\n        \"totalLikesTarget\": 412,\n        \"dailyLikes\": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],\n        \"likesSoFar\": 296,\n        \"followersGained\": 22,\n        \"pendingFollowerFraction\": 0.42187500000000011,\n        \"cashEarned\": 18,\n        \"pendingCashMicros\": 658500,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"boostBonusPercent\": 0,\n        \"daysCompleted\": 3\n      },\n      {\n        \"postIndex\": 1,\n        \"topicId\": \"fitness\",\n        \"creativity\": 6,\n        \"freshness\": 6,\n        \"visuals\": 8,\n        \"scoreSum\": 20,\n        \"rngFactor\": 1.045321098765432,\n        \"publishTickAbsolute\": 33,\n        \"totalLikesTarget\": 158,\n        \"dailyLikes\": [33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1],\n        \"likesSoFar\": 33,\n        \"followersGained\": 3,\n        \"pendingFollowerFraction\": 0.79999999999999993,\n        \"cashEarned\": 2,\n        \"pendingCashMicros\": 123456,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"boostBonusPercent\": 0,\n        \"daysCompleted\": 1\n      }\n    ]\n  }\n}";

        [Test]
        public void Migration_V4ToV5_AddsUsernameDefaults()
        {
            LoadResult result = LoadFixture(V4Fixture);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(4, result.LoadedFromVersion);
            Assert.AreEqual(SaveService.CurrentSchemaVersion, result.State.SchemaVersion);
            Assert.AreEqual("creator", result.State.Username);
            Assert.AreEqual(-1, result.State.LastUsernameChangeTick);

            Assert.AreEqual(12345, result.State.Seed);
            Assert.AreEqual(137, result.State.Followers);
            Assert.AreEqual(342, result.State.Cash);
            Assert.AreEqual(2, result.State.NextPostIndex);
            Assert.AreEqual(41, result.State.ClockTotalTicks);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(0.9612345678901234, p0.RngFactor);
            Assert.AreEqual(412, p0.TotalLikesTarget);
            Assert.AreEqual(296, p0.LikesSoFar);
            Assert.AreEqual(1000, p0.BurnoutPermille);

            // SPEC-content-scores.md §5.1 (authorized existing-test edit): the four new
            // post keys mean-fill from this post's own creativity/freshness/visuals
            // (7,10,6 -> mean 8), and ScoreSum stays untouched by the migration.
            Assert.AreEqual(8, p0.Production);
            Assert.AreEqual(8, p0.Engagement);
            Assert.AreEqual("", p0.FormatId);
            Assert.AreEqual("", p0.PolishCardId);
            Assert.AreEqual(23, p0.ScoreSum);
            CollectionAssert.AreEqual(new string[0], result.State.RecentCardIds);
        }

        // SPEC-content-scores.md §8 test 8: Migration_V4ToV5_PostsGainProductionEngagement.
        // A v4 fixture with posts (9,9,9) and (4,4,5) -> production == engagement == mean;
        // formatId/polishCardId default to ""; scoreSum untouched; recentCardIds == [].
        private const string V4FixtureWithNineAndFourFourFive =
            "{\n  \"schemaVersion\": 4,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 1,\n    \"followers\": 100,\n    \"cash\": 0,\n    \"energy\": -1,\n    \"nextPostIndex\": 2,\n    \"clockTotalTicks\": 10,\n    \"pendingEventId\": \"\",\n    \"lastEventTick\": -1,\n    \"nextPostReachBonusPercent\": 0,\n    \"pendingMilestoneId\": \"\",\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"recentEventIds\": [],\n    \"claimedMilestoneIds\": [],\n    \"posts\": [\n      {\n        \"postIndex\": 0,\n        \"topicId\": \"gaming\",\n        \"creativity\": 9,\n        \"freshness\": 9,\n        \"visuals\": 9,\n        \"scoreSum\": 27,\n        \"rngFactor\": 1.0,\n        \"publishTickAbsolute\": 0,\n        \"totalLikesTarget\": 100,\n        \"dailyLikes\": [10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 0, 0, 0],\n        \"likesSoFar\": 0,\n        \"followersGained\": 0,\n        \"pendingFollowerFraction\": 0.0,\n        \"cashEarned\": 0,\n        \"pendingCashMicros\": 0,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"boostBonusPercent\": 0,\n        \"daysCompleted\": 0\n      },\n      {\n        \"postIndex\": 1,\n        \"topicId\": \"gaming\",\n        \"creativity\": 4,\n        \"freshness\": 4,\n        \"visuals\": 5,\n        \"scoreSum\": 13,\n        \"rngFactor\": 1.0,\n        \"publishTickAbsolute\": 5,\n        \"totalLikesTarget\": 50,\n        \"dailyLikes\": [5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 0, 0, 0, 0],\n        \"likesSoFar\": 0,\n        \"followersGained\": 0,\n        \"pendingFollowerFraction\": 0.0,\n        \"cashEarned\": 0,\n        \"pendingCashMicros\": 0,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"boostBonusPercent\": 0,\n        \"daysCompleted\": 0\n      }\n    ]\n  }\n}";

        [Test]
        public void Migration_V4ToV5_PostsGainProductionEngagement()
        {
            LoadResult result = LoadFixture(V4FixtureWithNineAndFourFourFive);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(4, result.LoadedFromVersion);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            ContentPiece p1 = result.State.Posts.Find(p => p.PostIndex == 1);

            Assert.AreEqual(9, p0.Production);
            Assert.AreEqual(9, p0.Engagement);
            Assert.AreEqual("", p0.FormatId);
            Assert.AreEqual("", p0.PolishCardId);
            Assert.AreEqual(27, p0.ScoreSum);

            Assert.AreEqual(4, p1.Production);
            Assert.AreEqual(4, p1.Engagement);
            Assert.AreEqual("", p1.FormatId);
            Assert.AreEqual("", p1.PolishCardId);
            Assert.AreEqual(13, p1.ScoreSum);

            CollectionAssert.AreEqual(new string[0], result.State.RecentCardIds);
        }

        // SPEC-content-mastery.md §10 test 20: Migration_V4ToV5_AddsMasteryDefaults --
        // reuses the pre-Spec-A v4 canonical fixture (V4Fixture, no username/mastery
        // keys at all).
        [Test]
        public void Migration_V4ToV5_AddsMasteryDefaults()
        {
            LoadResult result = LoadFixture(V4Fixture);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(4, result.LoadedFromVersion);
            Assert.AreEqual(-1, result.State.LastPivotAnnounceTick);
            Assert.AreEqual(0, result.State.TopicMasteries.Count);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            ContentPiece p1 = result.State.Posts.Find(p => p.PostIndex == 1);
            Assert.IsFalse(p0.WasHyped);
            Assert.AreEqual(0, p0.HypeBonusLikes);
            Assert.AreEqual(0, p0.OffSpecChurn);
            Assert.IsFalse(p1.WasHyped);
            Assert.AreEqual(0, p1.HypeBonusLikes);
            Assert.AreEqual(0, p1.OffSpecChurn);

            // Every other field byte-identical.
            Assert.AreEqual(12345, result.State.Seed);
            Assert.AreEqual(137, result.State.Followers);
            Assert.AreEqual(342, result.State.Cash);
            Assert.AreEqual(0.9612345678901234, p0.RngFactor);
            Assert.AreEqual(412, p0.TotalLikesTarget);
            Assert.AreEqual(8, p0.Production);
            Assert.AreEqual(8, p0.Engagement);
        }

        // SPEC-content-scores.md §8 test 10: LegacyPost_LikeOutputBitIdentical. Loading a
        // v4 save with a mid-flight post through the Spec-D-updated codec/migration must
        // not disturb any already-stored simulation output -- production/engagement/
        // formatId/polishCardId are ADDITIVE fields; nothing recomputes TotalLikesTarget,
        // DailyLikes, CashEarned or FollowersGained.
        [Test]
        public void LegacyPost_LikeOutputBitIdentical()
        {
            LoadResult result = LoadFixture(V4Fixture);
            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0); // mid-flight: daysCompleted 3 of 14

            Assert.AreEqual(3, p0.DaysCompleted);
            Assert.AreEqual(412, p0.TotalLikesTarget);
            CollectionAssert.AreEqual(new[] { 87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2 }, p0.DailyLikes);
            Assert.AreEqual(18, p0.CashEarned);
            Assert.AreEqual(22, p0.FollowersGained);
        }

        // ---- SPEC-economy-time.md §11.2: re-homed out of the retired EnergyTests.cs
        // (Assets/_Game/Tests/_retired/EnergyTests.cs.txt). ----

        private const string V2FixtureNoEnergy =
            "{\n  \"schemaVersion\": 2,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 12345,\n    \"followers\": 137,\n    \"cash\": 342,\n    \"nextPostIndex\": 0,\n    \"clockTotalTicks\": 0,\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"posts\": []\n  }\n}";

        // SPEC-economy-migration.md §3: after v6 removes "energy" from the schema, the
        // v2->v3 STEP must still write it — the chain runs v2->v3->v4->v5->v6, and it
        // is v6 that removes the key, not this step. Re-homed and rewritten to call
        // MigrationV2ToV3.Migrate on a hand-built v2 node tree DIRECTLY (rather than
        // through SaveService.Load, which would run the full chain to v6 and strip
        // "energy" again) — this is the only way left to observe the step's own output.
        [Test]
        public void Migration_V2ToV3_SetsEnergyUnsetAndBumpsVersion()
        {
            JsonValue root = JsonParser.Parse(V2FixtureNoEnergy);
            var migration = new MigrationV2ToV3();

            JsonValue migrated = migration.Migrate(root);

            Assert.AreEqual(3, migrated["schemaVersion"].AsInt());
            JsonValue state = migrated["state"];
            Assert.AreEqual(-1, state["energy"].AsInt());
            Assert.AreEqual(12345, state["seed"].AsInt());
            Assert.AreEqual(137, state["followers"].AsInt());
            Assert.AreEqual(342, state["cash"].AsInt());
        }

        // Re-homed from EnergyTests.cs. NOTE (deviation from the spec's "unchanged in
        // substance" prediction, reported per this dispatch's brief rather than silently
        // adjusted): the original test's first half saved a GameState with Energy=46 and
        // asserted the written JSON contained "energy": 46 -- impossible now, GameState
        // has no Energy field and SaveCodec never writes the key at v6. Its second/third
        // halves hard-validated a v3 file's corrupt "energy" value (-2 -> hard corruption,
        // 500 -> loads fine, no upper bound). That HARD-validation rule no longer exists
        // -- v6's migration reads "energy" only to compute the one-time cash gift
        // (SPEC-economy-migration.md §4: GiftFor(banked) = clamp(banked,0,100)/5) and
        // then drops the key unconditionally; nothing hard-validates it any more.
        // Rewritten to pin that real v6 behaviour: -2 clamps to 0 -> no gift, no warning,
        // cash untouched; 500 clamps to 100 -> gift $20, cash += 20, and the migration
        // warning is present -- Loaded either way, never RecoveredFromCorruption.
        [Test]
        public void Save_V3_EnergyValueNeverCausesHardValidationFailure()
        {
            BalanceConfig cfg = BalanceConfig.Default();

            const string negJson =
                "{\n  \"schemaVersion\": 3,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 1,\n    \"followers\": 10,\n    \"cash\": 20,\n    \"energy\": -2,\n    \"nextPostIndex\": 0,\n    \"clockTotalTicks\": 0,\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"posts\": []\n  }\n}";
            var negStore = new InMemorySaveFileStore();
            negStore.SeedContents(negJson);
            LoadResult negResult = new SaveService(negStore).Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, negResult.Outcome);
            Assert.AreEqual(10, negResult.State.Followers);
            Assert.AreEqual(20, negResult.State.Cash); // clamp(-2,0,100)/5 = 0 -> no gift

            const string overJson =
                "{\n  \"schemaVersion\": 3,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 1,\n    \"followers\": 10,\n    \"cash\": 20,\n    \"energy\": 500,\n    \"nextPostIndex\": 0,\n    \"clockTotalTicks\": 0,\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"posts\": []\n  }\n}";
            var overStore = new InMemorySaveFileStore();
            overStore.SeedContents(overJson);
            LoadResult overResult = new SaveService(overStore).Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, overResult.Outcome);
            Assert.AreEqual(10, overResult.State.Followers);
            Assert.AreEqual(40, overResult.State.Cash); // clamp(500,0,100)/5 = 20 -> cash 20+20
        }
    }
}
