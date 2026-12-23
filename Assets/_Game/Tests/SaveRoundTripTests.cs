using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Saves;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    public class SaveRoundTripTests
    {
        // The SPEC-save-load.md §4.6 canonical fixture: seed 12345, 137 followers,
        // clock at tick 41, two retained posts (nextPostIndex 2).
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

        // Spec test 1: Save_ThenLoad_RoundTripsEveryFieldExactly.
        [Test]
        public void Save_ThenLoad_RoundTripsEveryFieldExactly()
        {
            GameState state = BuildCanonicalState();
            var store = new InMemorySaveFileStore();
            // A nonzero nowUnixMs avoids the S7 "saved-at-unknown" soft-validation
            // warning (SaveService's own ctor default is () => 0, which — per §6.3's
            // own S7 rule — would otherwise always produce exactly one warning here,
            // making this test's "Warnings.Count == 0" unsatisfiable via the spec's
            // literal zero-arg construction; verified empirically via the Unity test
            // run and logged as a discrepancy in the phase report).
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(12345, result.State.Seed);
            Assert.AreEqual(137, result.State.Followers);
            Assert.AreEqual(2, result.State.NextPostIndex);
            Assert.AreEqual(41, result.State.ClockTotalTicks);
            CollectionAssert.AreEqual(new[] { "fitness", "gaming", "gaming" }, result.State.RecentTopicIds);
            Assert.AreEqual(2, result.State.Posts.Count);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            ContentPiece p1 = result.State.Posts.Find(p => p.PostIndex == 1);
            Assert.NotNull(p0);
            Assert.NotNull(p1);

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
            Assert.AreEqual(3, p0.DaysCompleted);

            Assert.AreEqual("fitness", p1.TopicId);
            Assert.AreEqual(0.7999999999999999, p1.PendingFollowerFraction);

            Assert.AreEqual(0, result.Warnings.Count);
        }

        // Spec test 2: Save_ProducesExpectedJsonText — guards formatting drift against
        // the §4.6 canonical fixture, verbatim.
        //
        // SPEC-money-gear.md §5.6 update: schema v2 adds cash/ownedGearIds (state) and
        // cashEarned/pendingCashMicros (per post) at the key positions given in §5.2.
        // The three "R"-format double literals below are unchanged from the
        // already-verified v1 test (see git history) — this edit only inserts the new
        // integer/string fields, so no new double-formatting drift risk was introduced.
        //
        // SPEC-trends.md §6.3 update (the ONE authorized existing-test change for this
        // phase): two additive keys inserted between pendingCashMicros and daysCompleted
        // for both posts — "wasOnTrend": false, "trendBonusLikes": 0 (BuildCanonicalState's
        // posts never set these fields, so they default false/0). Still schema v2, no
        // migration — see §6.3's justification.
        [Test]
        public void Save_ProducesExpectedJsonText()
        {
            GameState state = BuildCanonicalState();
            state.Cash = 342;
            state.OwnedGearIds = new List<string> { "mic_t1", "ringlight_t1" };
            state.Posts[0].CashEarned = 18;
            state.Posts[0].PendingCashMicros = 658500;
            state.Posts[1].CashEarned = 2;
            state.Posts[1].PendingCashMicros = 123456;

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);

            // SPEC-content-identity.md §5 item 1 (authorized edit): schemaVersion 4->5;
            // "username"/"lastUsernameChangeTick" inserted after "pendingMilestoneId".
            // SPEC-content-pacing.md §6 (mechanical consequence, logged as a deviation
            // from Spec B's own "zero existing-test edits" framing — that framing covers
            // the balance RETUNE only; ContentPiece.BurnoutPermille is a genuinely new
            // saved field, the same class of change WasOnTrend/TrendBonusLikes/
            // BoostBonusPercent each required here before): "burnoutPermille" inserted
            // after "boostBonusPercent" for each post, defaulting to 1000 (neither post
            // in this fixture sets it).
            // SPEC-content-scores.md §5.1 / SPEC-content-mastery.md §7.1 (authorized edit,
            // exhaustive list per this dispatch's brief): "recentCardIds" inserted as an
            // ARRAY between "recentEventIds" and "claimedMilestoneIds" (the authoritative
            // v5 key order corrects Spec D §5.1's own prose, which had placed it in the
            // scalar block); "production"/"engagement"/"formatId"/"polishCardId" inserted
            // after "burnoutPermille" for each post, defaulting to 1/1/""/"" (neither post
            // in this fixture sets them -- ContentPiece.Production/Engagement default to
            // 1, the domain floor, not 0, so a save round-trip never trips the S24 repair).
            // SPEC-content-mastery.md §7.1/§7.2 (authorized edit): "lastPivotAnnounceTick"
            // inserted after "lastUsernameChangeTick" (scalar block); "masteryXp"
            // inserted (empty array -- no TopicMasteries in this fixture) after
            // "claimedMilestoneIds", before "posts" (array block); each post gains
            // "wasHyped"/"hypeBonusLikes"/"offSpecChurn" after "polishCardId", defaulting
            // to false/0/0 (neither post in this fixture sets them).
            // SPEC-economy-migration.md §2 (Spec D, v6): schemaVersion 5->6; "energy"
            // removed; 7 new scalars (billArrears..dayStartFollowers) inserted after
            // "lastPivotAnnounceTick"; "hustles" (empty array) inserted after
            // "masteryXp"; each post gains "budgetTierId"/"budgetOutcomeIndex"/
            // "wasConsequenceWeek" after "offSpecChurn". Regenerated verbatim from
            // SaveCodec.Write against this exact fixture (Unity eval, not hand-typed).
            const string expected =
                "{\n  \"schemaVersion\": 6,\n  \"savedAtUnixMs\": 1755878400000,\n  \"ticksPerGameDay\": 8,\n  \"state\": {\n    \"seed\": 12345,\n    \"followers\": 137,\n    \"cash\": 342,\n    \"nextPostIndex\": 2,\n    \"clockTotalTicks\": 41,\n    \"pendingEventId\": \"\",\n    \"lastEventTick\": -1,\n    \"nextPostReachBonusPercent\": 0,\n    \"pendingMilestoneId\": \"\",\n    \"username\": \"creator\",\n    \"lastUsernameChangeTick\": -1,\n    \"lastPivotAnnounceTick\": -1,\n    \"billArrears\": 0,\n    \"lastBillDay\": 0,\n    \"consequenceUntilDay\": -1,\n    \"hustleTicksUsedToday\": 0,\n    \"dayCashIn\": 0,\n    \"dayCashOut\": 0,\n    \"dayStartFollowers\": -1,\n    \"ownedGearIds\": [\"mic_t1\", \"ringlight_t1\"],\n    \"recentTopicIds\": [\"fitness\", \"gaming\", \"gaming\"],\n    \"recentEventIds\": [],\n    \"recentCardIds\": [],\n    \"claimedMilestoneIds\": [],\n    \"masteryXp\": [],\n    \"hustles\": [],\n    \"posts\": [\n      {\n        \"postIndex\": 0,\n        \"topicId\": \"gaming\",\n        \"creativity\": 7,\n        \"freshness\": 10,\n        \"visuals\": 6,\n        \"scoreSum\": 23,\n        \"rngFactor\": 0.9612345678901234,\n        \"publishTickAbsolute\": 12,\n        \"totalLikesTarget\": 412,\n        \"dailyLikes\": [87, 111, 68, 45, 31, 21, 15, 11, 7, 5, 4, 3, 2, 2],\n        \"likesSoFar\": 296,\n        \"followersGained\": 22,\n        \"pendingFollowerFraction\": 0.42187500000000011,\n        \"cashEarned\": 18,\n        \"pendingCashMicros\": 658500,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"boostBonusPercent\": 0,\n        \"burnoutPermille\": 1000,\n        \"production\": 1,\n        \"engagement\": 1,\n        \"formatId\": \"\",\n        \"polishCardId\": \"\",\n        \"wasHyped\": false,\n        \"hypeBonusLikes\": 0,\n        \"offSpecChurn\": 0,\n        \"budgetTierId\": \"\",\n        \"budgetOutcomeIndex\": -1,\n        \"wasConsequenceWeek\": false,\n        \"daysCompleted\": 3\n      },\n      {\n        \"postIndex\": 1,\n        \"topicId\": \"fitness\",\n        \"creativity\": 6,\n        \"freshness\": 6,\n        \"visuals\": 8,\n        \"scoreSum\": 20,\n        \"rngFactor\": 1.045321098765432,\n        \"publishTickAbsolute\": 33,\n        \"totalLikesTarget\": 158,\n        \"dailyLikes\": [33, 43, 26, 17, 12, 8, 6, 4, 3, 2, 1, 1, 1, 1],\n        \"likesSoFar\": 33,\n        \"followersGained\": 3,\n        \"pendingFollowerFraction\": 0.79999999999999993,\n        \"cashEarned\": 2,\n        \"pendingCashMicros\": 123456,\n        \"wasOnTrend\": false,\n        \"trendBonusLikes\": 0,\n        \"boostBonusPercent\": 0,\n        \"burnoutPermille\": 1000,\n        \"production\": 1,\n        \"engagement\": 1,\n        \"formatId\": \"\",\n        \"polishCardId\": \"\",\n        \"wasHyped\": false,\n        \"hypeBonusLikes\": 0,\n        \"offSpecChurn\": 0,\n        \"budgetTierId\": \"\",\n        \"budgetOutcomeIndex\": -1,\n        \"wasConsequenceWeek\": false,\n        \"daysCompleted\": 1\n      }\n    ]\n  }\n}";

            Assert.AreEqual(expected, store.Read());
        }

        // Spec test 3: Save_OmitsDerivedFields.
        [Test]
        public void Save_OmitsDerivedFields()
        {
            GameState state = BuildCanonicalState();
            state.SchemaVersion = 99;
            foreach (ContentPiece p in state.Posts)
            {
                p.TickLikes = LikeCurve.SplitTicks(p.DailyLikes, 8);
            }

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            string text = store.Read();

            StringAssert.DoesNotContain("\"tickLikes\"", text);
            StringAssert.DoesNotContain("\"isComplete\"", text);

            JsonValue root = JsonParser.Parse(text);
            // 5th authorized edit (orchestrator ruling, spec-gap of the same class as
            // SPEC-energy.md §6.6's 4): assert against CurrentSchemaVersion, not a
            // literal, so a future schema bump can't silently desync this test again.
            Assert.AreEqual(SaveService.CurrentSchemaVersion, root["schemaVersion"].AsInt());
            Assert.IsFalse(root["state"].TryGet("schemaVersion", out _));
        }

        // Spec test 22 (part 1): SaveLoad_RoundTripsCashAndGear.
        [Test]
        public void SaveLoad_RoundTripsCashAndGear()
        {
            GameState state = BuildCanonicalState();
            state.Cash = 1_234_567_890L;
            state.OwnedGearIds = new List<string> { "mic_t1", "phone_t1", "ringlight_t2" };
            state.Posts[0].PendingCashMicros = 999999;

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            LoadResult result = service.Load(cfg, null);

            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(1_234_567_890L, result.State.Cash);
            CollectionAssert.AreEqual(new[] { "mic_t1", "phone_t1", "ringlight_t2" }, result.State.OwnedGearIds);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(999999, p0.PendingCashMicros);
        }

        // SPEC-content-gear.md §9 test 14: Gear_AddsNoSaveKeys -- Spec F adds ZERO save
        // keys (verified §0: saves store gear as id strings only). A round-trip with all
        // 8 re-authored items owned produces JSON containing "ownedGearIds" as the only
        // gear-related key -- no bonusPoints/capBonus/baselineBonus/stageTickReduction/
        // effortModifier substring anywhere in the file.
        [Test]
        public void Gear_AddsNoSaveKeys()
        {
            GameState state = BuildCanonicalState();
            state.OwnedGearIds = new List<string>
            {
                "ringlight_t1", "ringlight_t2", "mic_t1", "mic_t2",
                "phone_t1", "phone_t2", "pc_t1", "pc_t2",
            };

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            string text = store.Read();

            StringAssert.Contains(
                "\"ownedGearIds\": [\"mic_t1\", \"mic_t2\", \"pc_t1\", \"pc_t2\", \"phone_t1\", \"phone_t2\", \"ringlight_t1\", \"ringlight_t2\"]",
                text);

            foreach (string forbidden in new[] { "bonusPoints", "capBonus", "baselineBonus", "stageTickReduction", "effortModifier", "EffortModifier" })
            {
                StringAssert.DoesNotContain(forbidden, text);
            }

            LoadResult result = service.Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            CollectionAssert.AreEqual(
                new[] { "mic_t1", "mic_t2", "pc_t1", "pc_t2", "phone_t1", "phone_t2", "ringlight_t1", "ringlight_t2" },
                result.State.OwnedGearIds);
        }

        // SPEC-content-mastery.md §10 test 21: Save_V5_AuthoritativeKeyOrderAndRoundTrip
        // -- the full §7.1 (scalars-then-arrays) + §7.2 (posts[] tail) order; masteryXp
        // sorted ordinal by topicId, zero-xp entries omitted; reload -> equal. Verified
        // via ordering (IndexOf) + parsed-content assertions rather than one giant
        // character-perfect literal (the writer prints an array-of-objects like masteryXp
        // multi-line, one field per line -- a hand-typed literal there is a needless
        // transcription-error risk the parse-based check avoids).
        [Test]
        public void Save_V5_AuthoritativeKeyOrderAndRoundTrip()
        {
            GameState state = BuildCanonicalState();
            state.LastPivotAnnounceTick = 100;
            state.OwnedGearIds = new List<string> { "mic_t1" };
            state.TopicMasteries = new List<Game.Core.Mastery.TopicMastery>
            {
                new Game.Core.Mastery.TopicMastery { TopicId = "gaming", Xp = 124 },
                new Game.Core.Mastery.TopicMastery { TopicId = "cooking", Xp = 372 },
                new Game.Core.Mastery.TopicMastery { TopicId = "fitness", Xp = 0 }, // omitted (Xp <= 0)
            };
            state.Posts[0].WasHyped = true;
            state.Posts[0].HypeBonusLikes = 1322;
            state.Posts[0].OffSpecChurn = 4;

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            string text = store.Read();

            // §7.1: scalars-then-arrays, contiguous. SPEC-economy-migration.md §2.1
            // (Spec D, v6): 7 new scalars now sit between lastPivotAnnounceTick and
            // ownedGearIds.
            StringAssert.Contains(
                "\"lastUsernameChangeTick\": -1,\n    \"lastPivotAnnounceTick\": 100,\n    \"billArrears\": 0,\n    \"lastBillDay\": 0,\n    \"consequenceUntilDay\": -1,\n    \"hustleTicksUsedToday\": 0,\n    \"dayCashIn\": 0,\n    \"dayCashOut\": 0,\n    \"dayStartFollowers\": -1,\n    \"ownedGearIds\"",
                text);

            int ownedGearIdx = text.IndexOf("\"ownedGearIds\"", System.StringComparison.Ordinal);
            int recentTopicIdx = text.IndexOf("\"recentTopicIds\"", System.StringComparison.Ordinal);
            int recentEventIdx = text.IndexOf("\"recentEventIds\"", System.StringComparison.Ordinal);
            int recentCardIdx = text.IndexOf("\"recentCardIds\"", System.StringComparison.Ordinal);
            int claimedIdx = text.IndexOf("\"claimedMilestoneIds\"", System.StringComparison.Ordinal);
            int masteryXpIdx = text.IndexOf("\"masteryXp\"", System.StringComparison.Ordinal);
            int postsIdx = text.IndexOf("\"posts\"", System.StringComparison.Ordinal);
            Assert.Less(ownedGearIdx, recentTopicIdx);
            Assert.Less(recentTopicIdx, recentEventIdx);
            Assert.Less(recentEventIdx, recentCardIdx);
            Assert.Less(recentCardIdx, claimedIdx);
            Assert.Less(claimedIdx, masteryXpIdx);
            Assert.Less(masteryXpIdx, postsIdx);

            // §7.2: the posts[] tail, contiguous, for the hyped post.
            // SPEC-economy-migration.md §2.3 (Spec D, v6): budgetTierId/
            // budgetOutcomeIndex/wasConsequenceWeek now sit between offSpecChurn and
            // daysCompleted.
            StringAssert.Contains(
                "\"polishCardId\": \"\",\n        \"wasHyped\": true,\n        \"hypeBonusLikes\": 1322,\n        \"offSpecChurn\": 4,\n        \"budgetTierId\": \"\",\n        \"budgetOutcomeIndex\": -1,\n        \"wasConsequenceWeek\": false,\n        \"daysCompleted\": 3",
                text);

            // masteryXp: sorted ascending ordinal by topicId, zero-xp entries omitted.
            JsonValue root = JsonParser.Parse(text);
            JsonValue masteryXpArr = root["state"]["masteryXp"];
            Assert.AreEqual(JsonKind.Array, masteryXpArr.Kind);
            Assert.AreEqual(2, masteryXpArr.Items.Count);
            Assert.AreEqual("cooking", masteryXpArr.Items[0]["topicId"].AsString());
            Assert.AreEqual(372, masteryXpArr.Items[0]["xp"].AsInt());
            Assert.AreEqual("gaming", masteryXpArr.Items[1]["topicId"].AsString());
            Assert.AreEqual(124, masteryXpArr.Items[1]["xp"].AsInt());

            LoadResult result = service.Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual(100, result.State.LastPivotAnnounceTick);
            Assert.AreEqual(2, result.State.TopicMasteries.Count);
            Game.Core.Mastery.TopicMastery gaming = result.State.TopicMasteries.Find(t => t.TopicId == "gaming");
            Game.Core.Mastery.TopicMastery cooking = result.State.TopicMasteries.Find(t => t.TopicId == "cooking");
            Assert.AreEqual(124, gaming.Xp);
            Assert.AreEqual(372, cooking.Xp);

            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.IsTrue(p0.WasHyped);
            Assert.AreEqual(1322, p0.HypeBonusLikes);
            Assert.AreEqual(4, p0.OffSpecChurn);
        }

        // Spec test 4: Load_RecomputesTickLikesFromDailyLikes.
        [Test]
        public void Load_RecomputesTickLikesFromDailyLikes()
        {
            GameState state = BuildCanonicalState();
            var store = new InMemorySaveFileStore();
            BalanceConfig cfg = BalanceConfig.Default();
            new SaveService(store).Save(state, cfg);

            LoadResult result = new SaveService(store).Load(cfg, null);
            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);

            Assert.AreEqual(112, p0.TickLikes.Length);
            CollectionAssert.AreEqual(LikeCurve.SplitTicks(p0.DailyLikes, 8), p0.TickLikes);

            var midSegment = new int[5];
            Array.Copy(p0.TickLikes, 24, midSegment, 0, 5);
            CollectionAssert.AreEqual(new[] { 6, 6, 6, 6, 6 }, midSegment);

            var tailSegment = new int[3];
            Array.Copy(p0.TickLikes, 29, tailSegment, 0, 3);
            CollectionAssert.AreEqual(new[] { 5, 5, 5 }, tailSegment);
        }

        // SPEC-trends.md §9 test 19: SaveLoad_RoundTripsTrendFields.
        [Test]
        public void SaveLoad_RoundTripsTrendFields()
        {
            GameState state = BuildCanonicalState();
            state.Posts[0].WasOnTrend = true;
            state.Posts[0].TrendBonusLikes = 135;

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            string text = store.Read();

            StringAssert.Contains("\"wasOnTrend\": true", text);
            StringAssert.Contains("\"trendBonusLikes\": 135", text);

            int cashIdx = text.IndexOf("\"pendingCashMicros\"", StringComparison.Ordinal);
            int wasOnTrendIdx = text.IndexOf("\"wasOnTrend\"", StringComparison.Ordinal);
            int trendBonusIdx = text.IndexOf("\"trendBonusLikes\"", StringComparison.Ordinal);
            int daysCompletedIdx = text.IndexOf("\"daysCompleted\"", StringComparison.Ordinal);
            Assert.Less(cashIdx, wasOnTrendIdx);
            Assert.Less(wasOnTrendIdx, trendBonusIdx);
            Assert.Less(trendBonusIdx, daysCompletedIdx);

            LoadResult result = service.Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            ContentPiece p1 = result.State.Posts.Find(p => p.PostIndex == 1);
            Assert.IsTrue(p0.WasOnTrend);
            Assert.AreEqual(135, p0.TrendBonusLikes);
            Assert.IsFalse(p1.WasOnTrend);
            Assert.AreEqual(0, p1.TrendBonusLikes);
        }

        // SPEC-events.md §10 test 27: SaveLoad_RoundTripsEventFields.
        [Test]
        public void SaveLoad_RoundTripsEventFields()
        {
            GameState state = BuildCanonicalState();
            state.PendingEventId = "evt_first_fan";
            state.LastEventTick = 96;
            state.NextPostReachBonusPercent = 30;
            state.RecentEventIds = new List<string> { "evt_a", "evt_b" };
            state.Posts[0].BoostBonusPercent = 30;

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            string text = store.Read();

            int clockIdx = text.IndexOf("\"clockTotalTicks\"", StringComparison.Ordinal);
            int pendingIdx = text.IndexOf("\"pendingEventId\"", StringComparison.Ordinal);
            int lastTickIdx = text.IndexOf("\"lastEventTick\"", StringComparison.Ordinal);
            int boostPctIdx = text.IndexOf("\"nextPostReachBonusPercent\"", StringComparison.Ordinal);
            int ownedGearIdx = text.IndexOf("\"ownedGearIds\"", StringComparison.Ordinal);
            int recentTopicIdx = text.IndexOf("\"recentTopicIds\"", StringComparison.Ordinal);
            int recentEventIdx = text.IndexOf("\"recentEventIds\"", StringComparison.Ordinal);
            int postsIdx = text.IndexOf("\"posts\"", StringComparison.Ordinal);
            Assert.Less(clockIdx, pendingIdx);
            Assert.Less(pendingIdx, lastTickIdx);
            Assert.Less(lastTickIdx, boostPctIdx);
            Assert.Less(boostPctIdx, ownedGearIdx);
            Assert.Less(recentTopicIdx, recentEventIdx);
            Assert.Less(recentEventIdx, postsIdx);

            LoadResult result = service.Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual("evt_first_fan", result.State.PendingEventId);
            Assert.AreEqual(96, result.State.LastEventTick);
            Assert.AreEqual(30, result.State.NextPostReachBonusPercent);
            CollectionAssert.AreEqual(new[] { "evt_a", "evt_b" }, result.State.RecentEventIds);
            ContentPiece p0Boost = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(30, p0Boost.BoostBonusPercent);
        }

        // SPEC-content-identity.md §8 test 21: Save_V5_KeyOrderAndRoundTrip.
        [Test]
        public void Save_V5_KeyOrderAndRoundTrip()
        {
            GameState state = BuildCanonicalState();
            state.Username = "MiA.VloGs";
            state.LastUsernameChangeTick = 41;

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            string text = store.Read();

            // SPEC-content-mastery.md §7.1 (authorized edit): "lastPivotAnnounceTick"
            // now sits between "lastUsernameChangeTick" and "ownedGearIds".
            // SPEC-economy-migration.md §2.1 (Spec D, v6): 7 new scalars now sit
            // between lastPivotAnnounceTick and ownedGearIds.
            StringAssert.Contains(
                "\"pendingMilestoneId\": \"\",\n    \"username\": \"MiA.VloGs\",\n    \"lastUsernameChangeTick\": 41,\n    \"lastPivotAnnounceTick\": -1,\n    \"billArrears\": 0,\n    \"lastBillDay\": 0,\n    \"consequenceUntilDay\": -1,\n    \"hustleTicksUsedToday\": 0,\n    \"dayCashIn\": 0,\n    \"dayCashOut\": 0,\n    \"dayStartFollowers\": -1,\n    \"ownedGearIds\"",
                text);

            LoadResult result = service.Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            Assert.AreEqual("MiA.VloGs", result.State.Username);
            Assert.AreEqual(41, result.State.LastUsernameChangeTick);
        }

        // SPEC-content-scores.md §8 test 9: Save_V5_PostKeyOrderAndRoundTrip -- exact
        // adjacency of the 4 new post keys (§5.1), plus recentCardIds' adjacency in the
        // state array block (SPEC-content-mastery.md §7.1's authoritative correction).
        [Test]
        public void Save_V5_PostKeyOrderAndRoundTrip()
        {
            GameState state = BuildCanonicalState();
            state.Posts[0].Production = 8;
            state.Posts[0].Engagement = 5;
            state.Posts[0].FormatId = "tutorial";
            state.Posts[0].PolishCardId = "card_trending_sound";
            state.RecentCardIds = new List<string> { "card_reshoot" };

            var store = new InMemorySaveFileStore();
            var service = new SaveService(store, () => 1755878400000L);
            BalanceConfig cfg = BalanceConfig.Default();

            service.Save(state, cfg);
            string text = store.Read();

            // SPEC-content-mastery.md §7.2 (mechanical consequence of the authoritative
            // posts[] key tail -- the 4 production/engagement/formatId/polishCardId
            // adjacency assertions this test owns are unaffected; the literal is
            // extended to include the 3 new keys §7.2 places between polishCardId and
            // daysCompleted). SPEC-economy-migration.md §2.3 (Spec D, v6): budgetTierId/
            // budgetOutcomeIndex/wasConsequenceWeek now sit between offSpecChurn and
            // daysCompleted.
            StringAssert.Contains(
                "\"burnoutPermille\": 1000,\n        \"production\": 8,\n        \"engagement\": 5,\n        \"formatId\": \"tutorial\",\n        \"polishCardId\": \"card_trending_sound\",\n        \"wasHyped\": false,\n        \"hypeBonusLikes\": 0,\n        \"offSpecChurn\": 0,\n        \"budgetTierId\": \"\",\n        \"budgetOutcomeIndex\": -1,\n        \"wasConsequenceWeek\": false,\n        \"daysCompleted\": 3",
                text);

            int recentEventIdx = text.IndexOf("\"recentEventIds\"", StringComparison.Ordinal);
            int recentCardIdx = text.IndexOf("\"recentCardIds\"", StringComparison.Ordinal);
            int claimedIdx = text.IndexOf("\"claimedMilestoneIds\"", StringComparison.Ordinal);
            Assert.Less(recentEventIdx, recentCardIdx);
            Assert.Less(recentCardIdx, claimedIdx);

            LoadResult result = service.Load(cfg, null);
            Assert.AreEqual(SaveLoadOutcome.Loaded, result.Outcome);
            ContentPiece p0 = result.State.Posts.Find(p => p.PostIndex == 0);
            Assert.AreEqual(8, p0.Production);
            Assert.AreEqual(5, p0.Engagement);
            Assert.AreEqual("tutorial", p0.FormatId);
            Assert.AreEqual("card_trending_sound", p0.PolishCardId);
            CollectionAssert.AreEqual(new[] { "card_reshoot" }, result.State.RecentCardIds);
        }
    }
}
