using System.Collections.Generic;
using Game.Core;
using Game.Core.Economy;
using Game.Core.Saves;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-economy-migration.md §7 (Spec D, 11 tests). Companion test 12 ("MigrationV2ToV3
    // still writes energy: -1 when called directly on a v2 node tree") lives in
    // SaveMigrationTests.Migration_V2ToV3_SetsEnergyUnsetAndBumpsVersion (§11.2 re-home).
    public class MigrationV5ToV6Tests
    {
        // A minimal, fully-populated v5 fixture (pre-Spec-D schema — still has "energy",
        // none of the v6 keys). All state-scalar defaults match SaveCodec's own v5
        // TryGet defaults so a bare V5Fixture() round-trips cleanly.
        private static string V5Fixture(
            int seed = 12345, int followers = 137, long cash = 342, int energy = 100,
            int nextPostIndex = 0, int clockTotalTicks = 0, int? envelopeTicksPerGameDay = 8,
            string pendingEventId = "", int lastEventTick = -1, int nextPostReachBonusPercent = 0,
            string recentEventIdsJson = "[]", string postsJson = "[]")
        {
            string tpd = envelopeTicksPerGameDay.HasValue ? envelopeTicksPerGameDay.Value.ToString() : "0";
            return "{\n  \"schemaVersion\": 5,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": " + tpd + ",\n  \"state\": {\n"
                + "    \"seed\": " + seed + ",\n"
                + "    \"followers\": " + followers + ",\n"
                + "    \"cash\": " + cash + ",\n"
                + "    \"energy\": " + energy + ",\n"
                + "    \"nextPostIndex\": " + nextPostIndex + ",\n"
                + "    \"clockTotalTicks\": " + clockTotalTicks + ",\n"
                + "    \"pendingEventId\": \"" + pendingEventId + "\",\n"
                + "    \"lastEventTick\": " + lastEventTick + ",\n"
                + "    \"nextPostReachBonusPercent\": " + nextPostReachBonusPercent + ",\n"
                + "    \"pendingMilestoneId\": \"\",\n"
                + "    \"username\": \"creator\",\n"
                + "    \"lastUsernameChangeTick\": -1,\n"
                + "    \"lastPivotAnnounceTick\": -1,\n"
                + "    \"ownedGearIds\": [],\n"
                + "    \"recentTopicIds\": [],\n"
                + "    \"recentEventIds\": " + recentEventIdsJson + ",\n"
                + "    \"recentCardIds\": [],\n"
                + "    \"claimedMilestoneIds\": [],\n"
                + "    \"masteryXp\": [],\n"
                + "    \"posts\": " + postsJson + "\n"
                + "  }\n}";
        }

        private const string OnePostJson =
            "[\n      {\n        \"postIndex\": 0,\n        \"topicId\": \"gaming\",\n        \"creativity\": 7,\n        \"freshness\": 10,\n        \"visuals\": 6,\n        \"scoreSum\": 23,\n        \"rngFactor\": 0.96,\n        \"publishTickAbsolute\": 12,\n        \"totalLikesTarget\": 412,\n        \"dailyLikes\": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],\n        \"likesSoFar\": 296,\n        \"followersGained\": 22,\n        \"pendingFollowerFraction\": 0.42,\n        \"cashEarned\": 18,\n        \"pendingCashMicros\": 658500,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"boostBonusPercent\": 0,\n        \"burnoutPermille\": 1000,\n        \"production\": 1,\n        \"engagement\": 1,\n        \"formatId\": \"\",\n        \"polishCardId\": \"\",\n        \"wasHyped\": false,\n        \"hypeBonusLikes\": 0,\n        \"offSpecChurn\": 0,\n        \"daysCompleted\": 3\n      }\n    ]";

        // ---- Test 1 ----

        [Test]
        public void Migration_V5ToV6_ExactTransform()
        {
            JsonValue root = JsonParser.Parse(V5Fixture(cash: 342, energy: 100, clockTotalTicks: 243, followers: 137, nextPostIndex: 1, postsJson: OnePostJson));
            var migration = new MigrationV5ToV6();

            JsonValue migrated = migration.Migrate(root);

            Assert.AreEqual(6, migrated["schemaVersion"].AsInt());
            JsonValue state = migrated["state"];
            Assert.IsFalse(state.TryGet("energy", out _), "energy must be removed");

            Assert.AreEqual(362, state["cash"].AsLong()); // 342 + GiftFor(100)=20
            Assert.AreEqual(0, state["billArrears"].AsInt());
            Assert.AreEqual(30, state["lastBillDay"].AsInt()); // 243/8 floor
            Assert.AreEqual(-1, state["consequenceUntilDay"].AsInt());
            Assert.AreEqual(0, state["hustleTicksUsedToday"].AsInt());
            Assert.AreEqual(0, state["dayCashIn"].AsInt());
            Assert.AreEqual(0, state["dayCashOut"].AsInt());
            Assert.AreEqual(137, state["dayStartFollowers"].AsInt());

            Assert.IsTrue(state.TryGet("hustles", out JsonValue hustles));
            Assert.AreEqual(JsonKind.Array, hustles.Kind);
            Assert.AreEqual(0, hustles.Items.Count);

            JsonValue post0 = state["posts"].Items[0];
            Assert.AreEqual("", post0["budgetTierId"].AsString());
            Assert.AreEqual(-1, post0["budgetOutcomeIndex"].AsInt());
            Assert.IsFalse(post0["wasConsequenceWeek"].AsBool());
        }

        // ---- Test 2 ----

        [TestCase(100, 20)]
        [TestCase(63, 12)]
        [TestCase(50, 10)]
        [TestCase(7, 1)]
        [TestCase(3, 0)]
        [TestCase(-1, 0)]
        [TestCase(250, 20)]
        public void Migration_V5ToV6_GiftAtEveryLevel(int banked, int expectedGift)
        {
            Assert.AreEqual(expectedGift, MigrationV5ToV6.GiftFor(banked));
        }

        [Test]
        public void Migration_V5ToV6_GiftAtEveryLevel_MaxGiftCashMatchesFormula()
        {
            Assert.AreEqual(20, MigrationV5ToV6.MaxGiftCash);
            Assert.AreEqual(MigrationV5ToV6.MaxGiftCash, MigrationV5ToV6.GiftFor(int.MaxValue));
        }

        // ---- Test 3 ----

        [Test]
        public void Migration_V5ToV6_GiftAddsToCashAndNeverReplaces()
        {
            JsonValue rootWithGift = JsonParser.Parse(V5Fixture(cash: 342, energy: 100));
            JsonValue migratedWithGift = new MigrationV5ToV6().Migrate(rootWithGift);
            Assert.AreEqual(362, migratedWithGift["state"]["cash"].AsLong());

            var store = new InMemorySaveFileStore();
            store.SeedContents(V5Fixture(cash: 0, energy: 0));
            LoadResult result = new SaveService(store).Load(BalanceConfig.Default(), null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(0, result.State.Cash);
            foreach (string w in result.Warnings)
            {
                Assert.IsFalse(w.StartsWith("energy-converted-to-cash:"), $"unexpected gift warning: {w}");
            }
        }

        // ---- Test 4 ----

        [Test]
        public void Migration_V5ToV6_LastBillDayIsCurrentDay()
        {
            JsonValue a = new MigrationV5ToV6().Migrate(JsonParser.Parse(V5Fixture(clockTotalTicks: 243, envelopeTicksPerGameDay: 8)));
            Assert.AreEqual(30, a["state"]["lastBillDay"].AsInt());

            JsonValue b = new MigrationV5ToV6().Migrate(JsonParser.Parse(V5Fixture(clockTotalTicks: 243, envelopeTicksPerGameDay: 0)));
            Assert.AreEqual(30, b["state"]["lastBillDay"].AsInt(), "falls back to the frozen 8-tick invariant");

            JsonValue c = new MigrationV5ToV6().Migrate(JsonParser.Parse(V5Fixture(clockTotalTicks: 0, envelopeTicksPerGameDay: 8)));
            Assert.AreEqual(0, c["state"]["lastBillDay"].AsInt());
        }

        // ---- Test 5 ----

        [Test]
        public void Migration_V5ToV6_GiftWarningSurfacesAndCarrierIsStripped()
        {
            var store = new InMemorySaveFileStore();
            store.SeedContents(V5Fixture(cash: 0, energy: 100));
            var service = new SaveService(store, () => 1755878400000L);

            LoadResult result = service.Load(BalanceConfig.Default(), null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.Contains("energy-converted-to-cash:20", new List<string>(result.Warnings));

            bool parsed = SaveWarnings.TryParseEnergyGift("energy-converted-to-cash:20", out long cash);
            Assert.IsTrue(parsed);
            Assert.AreEqual(20L, cash);
            Assert.IsFalse(SaveWarnings.TryParseEnergyGift("unknown-topic-id:x", out _));

            BalanceConfig cfg = BalanceConfig.Default();
            service.Save(result.State, cfg);
            string savedText = store.Read();
            StringAssert.DoesNotContain("__migrationNotices", savedText);
        }

        // ---- Test 6 ----

        // SPEC-save-load.md §4.7's fabricated v0 fixture (copied from
        // SaveMigrationTests.V0Fixture -- private to that class, reproduced here
        // verbatim so this file has no cross-class dependency). clockTotalTicks 20 is
        // load-bearing: 20/8 floor == 2, the pinned lastBillDay.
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

        [Test]
        public void Migration_ChainV0ToV6_EndToEnd()
        {
            var store = new InMemorySaveFileStore();
            store.SeedContents(V0Fixture);
            var service = new SaveService(store, () => 1755878400000L);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(0, result.LoadedFromVersion);
            Assert.AreEqual(6, result.State.SchemaVersion);
            Assert.IsNotNull(result.State.ClaimedMilestoneIds); // present (empty) -- intact, never null
            Assert.AreEqual(2, result.State.LastBillDay); // 20/8 floor

            foreach (ContentPiece p in result.State.Posts)
            {
                Assert.AreEqual("", p.BudgetTierId);
                Assert.AreEqual(-1, p.BudgetOutcomeIndex);
            }

            service.Save(result.State, BalanceConfig.Default());
            StringAssert.DoesNotContain("\"energy\"", store.Read());
        }

        // ---- Test 7 ----

        [Test]
        public void SaveRoundTrip_V6KeyOrderIsCanonical()
        {
            var state = new GameState
            {
                Seed = 1,
                Followers = 50,
                Cash = 100,
                NextPostIndex = 0,
                ClockTotalTicks = 16,
                BillArrears = 5,
                LastBillDay = 2,
                ConsequenceUntilDay = -1,
                HustleTicksUsedToday = 3,
                DayCashIn = 10,
                DayCashOut = 4,
                DayStartFollowers = 45,
                Hustles = new List<HustleRecord>
                {
                    new HustleRecord { Id = "dog_walk", Uses = 2, FlavorIndex = 1 },
                    new HustleRecord { Id = "cafe_shift", Uses = 0, FlavorIndex = 0 }, // zero-state -- omitted
                    new HustleRecord { Id = "sell_stuff", Uses = 1, FlavorIndex = 0 },
                },
            };

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            string text = store.Read();

            StringAssert.DoesNotContain("\"energy\"", text);

            JsonValue root = JsonParser.Parse(text);
            JsonValue hustles = root["state"]["hustles"];
            Assert.AreEqual(JsonKind.Array, hustles.Kind);
            Assert.AreEqual(2, hustles.Items.Count, "the zero-state entry (cafe_shift) is omitted");
            Assert.AreEqual("dog_walk", hustles.Items[0]["id"].AsString(), "sorted ascending ordinal");
            Assert.AreEqual("sell_stuff", hustles.Items[1]["id"].AsString());

            // §2.1 canonical scalar order: lastPivotAnnounceTick -> the 7 new scalars -> ownedGearIds.
            int lastPivotIdx = text.IndexOf("\"lastPivotAnnounceTick\"", System.StringComparison.Ordinal);
            int billArrearsIdx = text.IndexOf("\"billArrears\"", System.StringComparison.Ordinal);
            int lastBillDayIdx = text.IndexOf("\"lastBillDay\"", System.StringComparison.Ordinal);
            int consequenceIdx = text.IndexOf("\"consequenceUntilDay\"", System.StringComparison.Ordinal);
            int hustleTicksIdx = text.IndexOf("\"hustleTicksUsedToday\"", System.StringComparison.Ordinal);
            int dayCashInIdx = text.IndexOf("\"dayCashIn\"", System.StringComparison.Ordinal);
            int dayCashOutIdx = text.IndexOf("\"dayCashOut\"", System.StringComparison.Ordinal);
            int dayStartFollowersIdx = text.IndexOf("\"dayStartFollowers\"", System.StringComparison.Ordinal);
            int ownedGearIdx = text.IndexOf("\"ownedGearIds\"", System.StringComparison.Ordinal);
            Assert.Less(lastPivotIdx, billArrearsIdx);
            Assert.Less(billArrearsIdx, lastBillDayIdx);
            Assert.Less(lastBillDayIdx, consequenceIdx);
            Assert.Less(consequenceIdx, hustleTicksIdx);
            Assert.Less(hustleTicksIdx, dayCashInIdx);
            Assert.Less(dayCashInIdx, dayCashOutIdx);
            Assert.Less(dayCashOutIdx, dayStartFollowersIdx);
            Assert.Less(dayStartFollowersIdx, ownedGearIdx);

            // §2.2: hustles sits between masteryXp and posts.
            int masteryXpIdx = text.IndexOf("\"masteryXp\"", System.StringComparison.Ordinal);
            int hustlesIdx = text.IndexOf("\"hustles\"", System.StringComparison.Ordinal);
            int postsIdx = text.IndexOf("\"posts\"", System.StringComparison.Ordinal);
            Assert.Less(masteryXpIdx, hustlesIdx);
            Assert.Less(hustlesIdx, postsIdx);

            LoadResult result = service.Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(0, result.Warnings.Count);
            Assert.AreEqual(5, result.State.BillArrears);
            Assert.AreEqual(2, result.State.LastBillDay);
            Assert.AreEqual(3, result.State.HustleTicksUsedToday);
            Assert.AreEqual(10, result.State.DayCashIn);
            Assert.AreEqual(4, result.State.DayCashOut);
            Assert.AreEqual(45, result.State.DayStartFollowers);
            Assert.AreEqual(2, result.State.Hustles.Count);
        }

        // ---- Test 8 ----

        [Test]
        public void SaveValidation_V6SoftRules()
        {
            var store = new InMemorySaveFileStore();
            store.SeedContents(FixSoftRuleFixture());
            LoadResult result = new SaveService(store).Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            var warnings = new List<string>(result.Warnings);

            Assert.AreEqual(0, result.State.BillArrears);
            Assert.Contains("bill-arrears-clamped", warnings);

            Assert.AreEqual(4, result.State.HustleTicksUsedToday); // clamped to the placeholder max
            Assert.Contains("hustle-ticks-clamped", warnings);

            Assert.AreEqual(2, result.State.LastBillDay); // currentDayForBill = 16/8 = 2
            Assert.IsTrue(warnings.Exists(w => w.StartsWith("bill-last-day-clamped:")));

            Assert.AreEqual(0, result.State.DayCashIn);
            Assert.AreEqual(0, result.State.DayCashOut);
            Assert.Contains("day-cash-clamped", warnings);

            Assert.AreEqual(50, result.State.DayStartFollowers); // clamped to followers
            Assert.Contains("day-start-followers-clamped", warnings);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(-1, p0.BudgetOutcomeIndex);
            Assert.IsTrue(warnings.Exists(w => w.StartsWith("budget-outcome-unknown@post0")));
        }

        // Builds the S8 fixture without the brittle string-surgery this dispatch's first
        // draft attempted -- a plain, fully-written v6 JSON literal is clearer and safer.
        private static string FixSoftRuleFixture()
        {
            return "{\n  \"schemaVersion\": 6,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 1,\n    \"followers\": 50,\n    \"cash\": 20,\n    \"nextPostIndex\": 1,\n    \"clockTotalTicks\": 16,\n    \"pendingEventId\": \"\",\n    \"lastEventTick\": -1,\n    \"nextPostReachBonusPercent\": 0,\n    \"pendingMilestoneId\": \"\",\n    \"username\": \"creator\",\n    \"lastUsernameChangeTick\": -1,\n    \"lastPivotAnnounceTick\": -1,\n    \"billArrears\": -5,\n    \"lastBillDay\": 10,\n    \"consequenceUntilDay\": -1,\n    \"hustleTicksUsedToday\": 999,\n    \"dayCashIn\": -3,\n    \"dayCashOut\": -7,\n    \"dayStartFollowers\": 100,\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"recentEventIds\": [],\n    \"recentCardIds\": [],\n    \"claimedMilestoneIds\": [],\n    \"masteryXp\": [],\n    \"hustles\": [],\n    \"posts\": [\n      {\n        \"postIndex\": 0,\n        \"topicId\": \"gaming\",\n        \"creativity\": 7,\n        \"freshness\": 10,\n        \"visuals\": 6,\n        \"scoreSum\": 23,\n        \"rngFactor\": 0.96,\n        \"publishTickAbsolute\": 12,\n        \"totalLikesTarget\": 412,\n        \"dailyLikes\": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],\n        \"likesSoFar\": 296,\n        \"followersGained\": 22,\n        \"pendingFollowerFraction\": 0.42,\n        \"cashEarned\": 18,\n        \"pendingCashMicros\": 658500,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"boostBonusPercent\": 0,\n        \"burnoutPermille\": 1000,\n        \"production\": 1,\n        \"engagement\": 1,\n        \"formatId\": \"\",\n        \"polishCardId\": \"\",\n        \"wasHyped\": false,\n        \"hypeBonusLikes\": 0,\n        \"offSpecChurn\": 0,\n        \"budgetTierId\": \"\",\n        \"budgetOutcomeIndex\": 99,\n        \"wasConsequenceWeek\": false,\n        \"daysCompleted\": 3\n      }\n    ]\n  }\n}";
        }

        // ---- Test 9 ----

        [Test]
        public void Migration_V5ToV6_UnknownHustleIdSurvivesVerbatim()
        {
            const string fixture =
                "{\n  \"schemaVersion\": 6,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 1,\n    \"followers\": 50,\n    \"cash\": 20,\n    \"nextPostIndex\": 0,\n    \"clockTotalTicks\": 0,\n    \"pendingEventId\": \"\",\n    \"lastEventTick\": -1,\n    \"nextPostReachBonusPercent\": 0,\n    \"pendingMilestoneId\": \"\",\n    \"username\": \"creator\",\n    \"lastUsernameChangeTick\": -1,\n    \"lastPivotAnnounceTick\": -1,\n    \"billArrears\": 0,\n    \"lastBillDay\": 0,\n    \"consequenceUntilDay\": -1,\n    \"hustleTicksUsedToday\": 0,\n    \"dayCashIn\": 0,\n    \"dayCashOut\": 0,\n    \"dayStartFollowers\": 50,\n    \"ownedGearIds\": [],\n    \"recentTopicIds\": [],\n    \"recentEventIds\": [],\n    \"recentCardIds\": [],\n    \"claimedMilestoneIds\": [],\n    \"masteryXp\": [],\n    \"hustles\": [\n      { \"id\": \"hustle_ghost\", \"uses\": 3, \"flavorIndex\": 1 }\n    ],\n    \"posts\": []\n  }\n}";

            var store = new InMemorySaveFileStore();
            store.SeedContents(fixture);
            LoadResult result = new SaveService(store).Load(BalanceConfig.Default(), null, knownHustleIds: new List<string> { "cafe_shift", "dog_walk" });

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(1, result.State.Hustles.Count);
            Assert.AreEqual("hustle_ghost", result.State.Hustles[0].Id);
            Assert.AreEqual(3, result.State.Hustles[0].Uses);
            Assert.Contains("unknown-hustle-id:hustle_ghost", new List<string>(result.Warnings));
        }

        // ---- Test 10 ----

        private sealed class SpyMigration : ISaveMigration
        {
            public bool WasCalled;
            public int FromVersion => 6;
            public JsonValue Migrate(JsonValue root)
            {
                WasCalled = true;
                return root;
            }
        }

        [Test]
        public void Migration_V5ToV6_NotRunForV6File()
        {
            var spy = new SpyMigration();
            var migrations = new List<ISaveMigration>(SaveMigrations.All) { spy };

            var store = new InMemorySaveFileStore();
            store.SeedContents(FixSoftRuleFixture()); // any well-formed v6 file
            var service = new SaveService(store, migrations: migrations);

            LoadResult result = service.Load(BalanceConfig.Default(), null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(6, result.LoadedFromVersion);
            Assert.IsFalse(spy.WasCalled, "the migration loop must never run when version == CurrentSchemaVersion");
        }

        // ---- Test 11 ----

        [Test]
        public void Migration_V5ToV6_LeavesEventStateUntouched()
        {
            JsonValue root = JsonParser.Parse(V5Fixture(
                pendingEventId: "evt_first_fan", lastEventTick: 15, nextPostReachBonusPercent: 25,
                recentEventIdsJson: "[\"evt_a\", \"evt_b\"]"));

            JsonValue migrated = new MigrationV5ToV6().Migrate(root);
            JsonValue state = migrated["state"];

            Assert.AreEqual("evt_first_fan", state["pendingEventId"].AsString());
            Assert.AreEqual(15, state["lastEventTick"].AsInt());
            Assert.AreEqual(25, state["nextPostReachBonusPercent"].AsInt());
            Assert.AreEqual(2, state["recentEventIds"].Items.Count);
            Assert.AreEqual("evt_a", state["recentEventIds"].Items[0].AsString());
            Assert.AreEqual("evt_b", state["recentEventIds"].Items[1].AsString());
        }
    }
}
