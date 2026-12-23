using System.Collections.Generic;
using Game.Core.Economy;
using Game.Core.Mastery;
using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>
    /// Explicit, reflection-free GameState &lt;-&gt; JsonValue mapping. Key order fixed
    /// per SPEC-save-load.md §4.2-§4.4. Binding failures (missing/wrong-typed keys)
    /// throw SaveFormatException, which SaveService.Load converts into a corruption
    /// LoadResult — Read never lets a partially-built GameState escape.
    /// </summary>
    public static class SaveCodec
    {
        public static JsonValue Write(SaveEnvelope env)
        {
            JsonValue root = JsonValue.Object();
            root["schemaVersion"] = JsonValue.Int(env.SchemaVersion);
            root["savedAtUnixMs"] = JsonValue.Int(env.SavedAtUnixMs);
            root["ticksPerGameDay"] = JsonValue.Int(env.TicksPerGameDay);
            root["state"] = WriteState(env.State);
            return root;
        }

        private static JsonValue WriteState(GameState state)
        {
            JsonValue obj = JsonValue.Object();
            obj["seed"] = JsonValue.Int(state.Seed);
            obj["followers"] = JsonValue.Int(state.Followers);
            obj["cash"] = JsonValue.Int(state.Cash);
            obj["nextPostIndex"] = JsonValue.Int(state.NextPostIndex);
            obj["clockTotalTicks"] = JsonValue.Int(state.ClockTotalTicks);
            obj["pendingEventId"] = JsonValue.Str(state.PendingEventId ?? "");
            obj["lastEventTick"] = JsonValue.Int(state.LastEventTick);
            obj["nextPostReachBonusPercent"] = JsonValue.Int(state.NextPostReachBonusPercent);
            obj["pendingMilestoneId"] = JsonValue.Str(state.PendingMilestoneId ?? "");
            obj["username"] = JsonValue.Str(state.Username ?? GameState.DefaultUsername);
            obj["lastUsernameChangeTick"] = JsonValue.Int(state.LastUsernameChangeTick);
            obj["lastPivotAnnounceTick"] = JsonValue.Int(state.LastPivotAnnounceTick);

            // SPEC-economy-migration.md §2.1: Spec B's 4 scalars, then Spec C's 3 --
            // canonical order, all TryGet-defaulted on read (house rule §6.1: none of
            // this is entitlement-class).
            obj["billArrears"] = JsonValue.Int(state.BillArrears);
            obj["lastBillDay"] = JsonValue.Int(state.LastBillDay);
            obj["consequenceUntilDay"] = JsonValue.Int(state.ConsequenceUntilDay);
            obj["hustleTicksUsedToday"] = JsonValue.Int(state.HustleTicksUsedToday);
            obj["dayCashIn"] = JsonValue.Int(state.DayCashIn);
            obj["dayCashOut"] = JsonValue.Int(state.DayCashOut);
            obj["dayStartFollowers"] = JsonValue.Int(state.DayStartFollowers);

            var sortedGearIds = new List<string>(state.OwnedGearIds);
            sortedGearIds.Sort(string.CompareOrdinal);
            JsonValue ownedGearIds = JsonValue.Array();
            foreach (string id in sortedGearIds) ownedGearIds.Add(JsonValue.Str(id));
            obj["ownedGearIds"] = ownedGearIds;

            JsonValue recent = JsonValue.Array();
            foreach (string id in state.RecentTopicIds) recent.Add(JsonValue.Str(id));
            obj["recentTopicIds"] = recent;

            JsonValue recentEvents = JsonValue.Array();
            foreach (string id in state.RecentEventIds) recentEvents.Add(JsonValue.Str(id));
            obj["recentEventIds"] = recentEvents;

            // SPEC-content-mastery.md §7.1 (the authoritative v5 key order): recentCardIds
            // is an ARRAY, adjacent to recentTopicIds/recentEventIds -- NOT inside the
            // scalar block (SPEC-content-creation.md §4.4 / SPEC-content-scores.md §5.1's
            // own prose placed it there; this is the correction).
            JsonValue recentCards = JsonValue.Array();
            foreach (string id in state.RecentCardIds) recentCards.Add(JsonValue.Str(id));
            obj["recentCardIds"] = recentCards;

            var sortedMilestoneIds = new List<string>(state.ClaimedMilestoneIds);
            sortedMilestoneIds.Sort(string.CompareOrdinal);
            JsonValue claimedMilestoneIds = JsonValue.Array();
            foreach (string id in sortedMilestoneIds) claimedMilestoneIds.Add(JsonValue.Str(id));
            obj["claimedMilestoneIds"] = claimedMilestoneIds;

            // SPEC-content-mastery.md §7.1: sorted ascending by topicId (ordinal), skips
            // entries with Xp <= 0 -- mirrors ownedGearIds/claimedMilestoneIds.
            var masteryEntries = new List<TopicMastery>();
            foreach (TopicMastery tm in state.TopicMasteries)
            {
                if (tm.Xp > 0) masteryEntries.Add(tm);
            }
            masteryEntries.Sort((a, b) => string.CompareOrdinal(a.TopicId, b.TopicId));
            JsonValue masteryXp = JsonValue.Array();
            foreach (TopicMastery tm in masteryEntries)
            {
                JsonValue entry = JsonValue.Object();
                entry["topicId"] = JsonValue.Str(tm.TopicId);
                entry["xp"] = JsonValue.Int(tm.Xp);
                masteryXp.Add(entry);
            }
            obj["masteryXp"] = masteryXp;

            // SPEC-economy-migration.md §2.2 (Spec B): the masteryXp shape verbatim --
            // sorted ascending by id ordinal, entries with uses == 0 && flavorIndex == 0
            // skipped. Inert this dispatch (HustleService not yet built), but the array
            // must round-trip so a hand-authored fixture survives a Save().
            var sortedHustles = new List<HustleRecord>();
            foreach (HustleRecord h in state.Hustles)
            {
                if (h.Uses != 0 || h.FlavorIndex != 0) sortedHustles.Add(h);
            }
            sortedHustles.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            JsonValue hustles = JsonValue.Array();
            foreach (HustleRecord h in sortedHustles)
            {
                JsonValue entry = JsonValue.Object();
                entry["id"] = JsonValue.Str(h.Id);
                entry["uses"] = JsonValue.Int(h.Uses);
                entry["flavorIndex"] = JsonValue.Int(h.FlavorIndex);
                hustles.Add(entry);
            }
            obj["hustles"] = hustles;

            var sorted = new List<ContentPiece>(state.Posts);
            sorted.Sort((a, b) => a.PostIndex.CompareTo(b.PostIndex));

            JsonValue posts = JsonValue.Array();
            foreach (ContentPiece p in sorted) posts.Add(WritePost(p));
            obj["posts"] = posts;

            return obj;
        }

        private static JsonValue WritePost(ContentPiece p)
        {
            JsonValue obj = JsonValue.Object();
            obj["postIndex"] = JsonValue.Int(p.PostIndex);
            obj["topicId"] = JsonValue.Str(p.TopicId);
            obj["creativity"] = JsonValue.Int(p.Creativity);
            obj["freshness"] = JsonValue.Int(p.Freshness);
            obj["visuals"] = JsonValue.Int(p.Visuals);
            obj["scoreSum"] = JsonValue.Int(p.ScoreSum);
            obj["rngFactor"] = JsonValue.Num(p.RngFactor);
            obj["publishTickAbsolute"] = JsonValue.Int(p.PublishTickAbsolute);
            obj["totalLikesTarget"] = JsonValue.Int(p.TotalLikesTarget);

            JsonValue daily = JsonValue.Array();
            foreach (int v in p.DailyLikes) daily.Add(JsonValue.Int(v));
            obj["dailyLikes"] = daily;

            obj["likesSoFar"] = JsonValue.Int(p.LikesSoFar);
            obj["followersGained"] = JsonValue.Int(p.FollowersGained);
            obj["pendingFollowerFraction"] = JsonValue.Num(p.PendingFollowerFraction);
            obj["cashEarned"] = JsonValue.Int(p.CashEarned);
            obj["pendingCashMicros"] = JsonValue.Int(p.PendingCashMicros);
            obj["wasOnTrend"] = JsonValue.Bool(p.WasOnTrend);
            obj["trendBonusLikes"] = JsonValue.Int(p.TrendBonusLikes);
            obj["boostBonusPercent"] = JsonValue.Int(p.BoostBonusPercent);
            obj["burnoutPermille"] = JsonValue.Int(p.BurnoutPermille);

            // SPEC-content-scores.md §5.1 / SPEC-content-creation.md §8: the 4 new post
            // keys, appended after "burnoutPermille", before "daysCompleted".
            obj["production"] = JsonValue.Int(p.Production);
            obj["engagement"] = JsonValue.Int(p.Engagement);
            obj["formatId"] = JsonValue.Str(p.FormatId ?? "");
            obj["polishCardId"] = JsonValue.Str(p.PolishCardId ?? "");

            // SPEC-content-mastery.md §7.2: the authoritative v5 posts[] key tail --
            // appended after "polishCardId", before "daysCompleted".
            obj["wasHyped"] = JsonValue.Bool(p.WasHyped);
            obj["hypeBonusLikes"] = JsonValue.Int(p.HypeBonusLikes);
            obj["offSpecChurn"] = JsonValue.Int(p.OffSpecChurn);

            // SPEC-economy-migration.md §2.3: Spec A's 2 (budgetTierId/budgetOutcomeIndex)
            // then Spec B's 1 (wasConsequenceWeek) -- canonical order, appended after
            // "offSpecChurn", before "daysCompleted". Inert this dispatch.
            obj["budgetTierId"] = JsonValue.Str(p.BudgetTierId ?? "");
            obj["budgetOutcomeIndex"] = JsonValue.Int(p.BudgetOutcomeIndex);
            obj["wasConsequenceWeek"] = JsonValue.Bool(p.WasConsequenceWeek);

            obj["daysCompleted"] = JsonValue.Int(p.DaysCompleted);
            return obj;
        }

        public static SaveEnvelope Read(JsonValue root)
        {
            if (root == null || root.Kind != JsonKind.Object)
            {
                throw new SaveFormatException("Root is not an object.");
            }

            var env = new SaveEnvelope
            {
                SchemaVersion = root.TryGet("schemaVersion", out JsonValue sv) ? sv.AsInt() : 0,
                SavedAtUnixMs = root.TryGet("savedAtUnixMs", out JsonValue sa) ? sa.AsLong() : 0L,
                TicksPerGameDay = root.TryGet("ticksPerGameDay", out JsonValue tp) ? tp.AsInt() : 0,
            };

            if (!root.TryGet("state", out JsonValue stateVal) || stateVal.Kind != JsonKind.Object)
            {
                throw new SaveFormatException("Missing or invalid 'state' object.");
            }

            env.State = ReadState(stateVal);
            return env;
        }

        private static GameState ReadState(JsonValue obj)
        {
            var state = new GameState
            {
                Seed = RequireInt(obj, "seed"),
                Followers = RequireInt(obj, "followers"),
                Cash = RequireLong(obj, "cash"),
                NextPostIndex = RequireInt(obj, "nextPostIndex"),
                ClockTotalTicks = RequireInt(obj, "clockTotalTicks"),
                OwnedGearIds = new List<string>(),
                RecentTopicIds = new List<string>(),
                RecentEventIds = new List<string>(),
                RecentCardIds = new List<string>(),
                Posts = new List<ContentPiece>(),
            };

            state.PendingEventId = obj.TryGet("pendingEventId", out JsonValue pei) ? pei.AsString() : "";
            state.LastEventTick = obj.TryGet("lastEventTick", out JsonValue let) ? let.AsInt() : GameState.EventTickNever;
            state.NextPostReachBonusPercent = obj.TryGet("nextPostReachBonusPercent", out JsonValue nprbp) ? nprbp.AsInt() : 0;
            state.PendingMilestoneId = obj.TryGet("pendingMilestoneId", out JsonValue pmi) ? pmi.AsString() : "";
            state.Username = obj.TryGet("username", out JsonValue un) ? un.AsString() : GameState.DefaultUsername;
            state.LastUsernameChangeTick = obj.TryGet("lastUsernameChangeTick", out JsonValue luct) ? luct.AsInt() : GameState.UsernameNeverChanged;
            state.LastPivotAnnounceTick = obj.TryGet("lastPivotAnnounceTick", out JsonValue lpat) ? lpat.AsInt() : GameState.PivotNeverAnnounced;

            // SPEC-economy-migration.md §2.1: Spec B's 4 scalars, then Spec C's 3 --
            // every one TryGet, none Require (house rule §6.1).
            state.BillArrears = obj.TryGet("billArrears", out JsonValue ba) ? ba.AsLong() : 0L;
            state.LastBillDay = obj.TryGet("lastBillDay", out JsonValue lbd) ? lbd.AsInt() : 0;
            state.ConsequenceUntilDay = obj.TryGet("consequenceUntilDay", out JsonValue cud) ? cud.AsInt() : GameState.ConsequenceNever;
            state.HustleTicksUsedToday = obj.TryGet("hustleTicksUsedToday", out JsonValue htu) ? htu.AsInt() : 0;
            state.DayCashIn = obj.TryGet("dayCashIn", out JsonValue dci) ? dci.AsLong() : 0L;
            state.DayCashOut = obj.TryGet("dayCashOut", out JsonValue dco) ? dco.AsLong() : 0L;
            state.DayStartFollowers = obj.TryGet("dayStartFollowers", out JsonValue dsf) ? dsf.AsInt() : GameState.DayStartFollowersUnset;

            if (obj.TryGet("ownedGearIds", out JsonValue ownedGearIds))
            {
                if (ownedGearIds.Kind != JsonKind.Array)
                {
                    throw new SaveFormatException("'ownedGearIds' is not an array.");
                }
                foreach (JsonValue item in ownedGearIds.Items) state.OwnedGearIds.Add(item.AsString());
            }

            if (obj.TryGet("recentTopicIds", out JsonValue recent))
            {
                if (recent.Kind != JsonKind.Array)
                {
                    throw new SaveFormatException("'recentTopicIds' is not an array.");
                }
                foreach (JsonValue item in recent.Items) state.RecentTopicIds.Add(item.AsString());
            }

            if (obj.TryGet("recentEventIds", out JsonValue recentEvents))
            {
                if (recentEvents.Kind != JsonKind.Array)
                {
                    throw new SaveFormatException("'recentEventIds' is not an array.");
                }
                foreach (JsonValue item in recentEvents.Items) state.RecentEventIds.Add(item.AsString());
            }

            if (obj.TryGet("recentCardIds", out JsonValue recentCards))
            {
                if (recentCards.Kind != JsonKind.Array)
                {
                    throw new SaveFormatException("'recentCardIds' is not an array.");
                }
                foreach (JsonValue item in recentCards.Items) state.RecentCardIds.Add(item.AsString());
            }

            // SPEC-content-mastery.md §7: TryGet, not Require (house rule §6.1 --
            // ownedGearIds precedent: a purchase-record-like field re-grants nothing on
            // absence, unlike claimedMilestoneIds which is money-class).
            state.TopicMasteries = new List<TopicMastery>();
            if (obj.TryGet("masteryXp", out JsonValue masteryXp))
            {
                if (masteryXp.Kind != JsonKind.Array)
                {
                    throw new SaveFormatException("'masteryXp' is not an array.");
                }
                foreach (JsonValue item in masteryXp.Items)
                {
                    string topicId = item.TryGet("topicId", out JsonValue tid) ? tid.AsString() : "";
                    int xp = item.TryGet("xp", out JsonValue xpv) ? xpv.AsInt() : 0;
                    if (!string.IsNullOrEmpty(topicId))
                    {
                        state.TopicMasteries.Add(new TopicMastery { TopicId = topicId, Xp = xp });
                    }
                }
            }

            // SPEC-economy-migration.md §2.2 (Spec B): TryGet, default [] -- inert this
            // dispatch, but must round-trip. Unknown ids are kept verbatim (S19,
            // SaveService's job, not the codec's).
            state.Hustles = new List<HustleRecord>();
            if (obj.TryGet("hustles", out JsonValue hustles))
            {
                if (hustles.Kind != JsonKind.Array)
                {
                    throw new SaveFormatException("'hustles' is not an array.");
                }
                foreach (JsonValue item in hustles.Items)
                {
                    string id = item.TryGet("id", out JsonValue hid) ? hid.AsString() : "";
                    int uses = item.TryGet("uses", out JsonValue hu) ? hu.AsInt() : 0;
                    int flavorIndex = item.TryGet("flavorIndex", out JsonValue hf) ? hf.AsInt() : 0;
                    if (!string.IsNullOrEmpty(id))
                    {
                        state.Hustles.Add(new HustleRecord { Id = id, Uses = uses, FlavorIndex = flavorIndex });
                    }
                }
            }

            // SPEC-milestones.md §6.1: Require key — the migration gate. Absence here
            // means either a pre-v4 file that skipped migration (a codec bug) or a
            // hand-truncated file; a granted-entitlement field must fail loud, not
            // silently default to [].
            if (!obj.TryGet("claimedMilestoneIds", out JsonValue claimedMilestoneIds))
            {
                throw new SaveFormatException("Missing 'claimedMilestoneIds'.");
            }
            if (claimedMilestoneIds.Kind != JsonKind.Array)
            {
                throw new SaveFormatException("'claimedMilestoneIds' is not an array.");
            }
            foreach (JsonValue item in claimedMilestoneIds.Items) state.ClaimedMilestoneIds.Add(item.AsString());

            if (!obj.TryGet("posts", out JsonValue posts) || posts.Kind != JsonKind.Array)
            {
                throw new SaveFormatException("Missing or invalid 'posts' array.");
            }
            foreach (JsonValue item in posts.Items) state.Posts.Add(ReadPost(item));

            return state;
        }

        private static ContentPiece ReadPost(JsonValue obj)
        {
            if (obj.Kind != JsonKind.Object)
            {
                throw new SaveFormatException("Post entry is not an object.");
            }

            var piece = new ContentPiece
            {
                PostIndex = RequireInt(obj, "postIndex"),
                TopicId = RequireString(obj, "topicId"),
                Creativity = RequireInt(obj, "creativity"),
                Freshness = RequireInt(obj, "freshness"),
                Visuals = RequireInt(obj, "visuals"),
                ScoreSum = RequireInt(obj, "scoreSum"),
                RngFactor = RequireDouble(obj, "rngFactor"),
                PublishTickAbsolute = RequireInt(obj, "publishTickAbsolute"),
                TotalLikesTarget = RequireInt(obj, "totalLikesTarget"),
            };

            if (!obj.TryGet("dailyLikes", out JsonValue daily) || daily.Kind != JsonKind.Array)
            {
                throw new SaveFormatException("Missing or invalid 'dailyLikes' array.");
            }
            piece.DailyLikes = new int[daily.Items.Count];
            for (int i = 0; i < daily.Items.Count; i++) piece.DailyLikes[i] = daily.Items[i].AsInt();

            piece.LikesSoFar = RequireInt(obj, "likesSoFar");
            piece.FollowersGained = RequireInt(obj, "followersGained");
            piece.PendingFollowerFraction = obj.TryGet("pendingFollowerFraction", out JsonValue pf) ? pf.AsDouble() : 0.0;
            piece.CashEarned = obj.TryGet("cashEarned", out JsonValue ce) ? ce.AsLong() : 0L;
            piece.PendingCashMicros = obj.TryGet("pendingCashMicros", out JsonValue pcm) ? pcm.AsInt() : 0;
            piece.WasOnTrend = obj.TryGet("wasOnTrend", out JsonValue wot) && wot.AsBool();
            piece.TrendBonusLikes = obj.TryGet("trendBonusLikes", out JsonValue tbl) ? tbl.AsInt() : 0;
            piece.BoostBonusPercent = obj.TryGet("boostBonusPercent", out JsonValue bbp) ? bbp.AsInt() : 0;
            piece.BurnoutPermille = obj.TryGet("burnoutPermille", out JsonValue bp) ? bp.AsInt() : 1000;

            // SPEC-content-scores.md §5.1: production/engagement TryGet-default to the
            // mean-fill of the already-parsed creativity/freshness/visuals (never Require
            // -- a score is not an entitlement); formatId/polishCardId default to "".
            int meanFill = (int)MathUtil.RoundHalfAway((piece.Creativity + piece.Freshness + piece.Visuals) / 3.0);
            piece.Production = obj.TryGet("production", out JsonValue prod) ? prod.AsInt() : meanFill;
            piece.Engagement = obj.TryGet("engagement", out JsonValue eng) ? eng.AsInt() : meanFill;
            piece.FormatId = obj.TryGet("formatId", out JsonValue fid) ? fid.AsString() : "";
            piece.PolishCardId = obj.TryGet("polishCardId", out JsonValue pcid) ? pcid.AsString() : "";

            // SPEC-content-mastery.md §7.2: TryGet-defaulted (false/0/0) -- a legacy post
            // never hyped, never churned.
            piece.WasHyped = obj.TryGet("wasHyped", out JsonValue wh) && wh.AsBool();
            piece.HypeBonusLikes = obj.TryGet("hypeBonusLikes", out JsonValue hbl) ? hbl.AsInt() : 0;
            piece.OffSpecChurn = obj.TryGet("offSpecChurn", out JsonValue osc) ? osc.AsInt() : 0;

            // SPEC-economy-migration.md §2.3: Spec A's 2, then Spec B's 1. Inert this
            // dispatch, TryGet-defaulted so a v6 file missing them (hand-truncated, or a
            // pre-Spec-A-and-B post) still binds.
            piece.BudgetTierId = obj.TryGet("budgetTierId", out JsonValue btid) ? btid.AsString() : "";
            piece.BudgetOutcomeIndex = obj.TryGet("budgetOutcomeIndex", out JsonValue boi) ? boi.AsInt() : -1;
            piece.WasConsequenceWeek = obj.TryGet("wasConsequenceWeek", out JsonValue wcw) && wcw.AsBool();

            piece.DaysCompleted = RequireInt(obj, "daysCompleted");

            return piece;
        }

        private static int RequireInt(JsonValue obj, string key)
        {
            if (!obj.TryGet(key, out JsonValue v)) throw new SaveFormatException($"Missing '{key}'.");
            return v.AsInt();
        }

        private static long RequireLong(JsonValue obj, string key)
        {
            if (!obj.TryGet(key, out JsonValue v)) throw new SaveFormatException($"Missing '{key}'.");
            return v.AsLong();
        }

        private static string RequireString(JsonValue obj, string key)
        {
            if (!obj.TryGet(key, out JsonValue v)) throw new SaveFormatException($"Missing '{key}'.");
            return v.AsString();
        }

        private static double RequireDouble(JsonValue obj, string key)
        {
            if (!obj.TryGet(key, out JsonValue v)) throw new SaveFormatException($"Missing '{key}'.");
            return v.AsDouble();
        }
    }
}
