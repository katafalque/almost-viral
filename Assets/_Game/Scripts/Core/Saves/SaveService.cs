using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core.Mastery;
using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>
    /// Orchestrates the save/load pipeline described in SPEC-save-load.md §6.
    /// Load never throws — every failure path returns a LoadResult (Test 16).
    /// </summary>
    public sealed class SaveService : ISaveService
    {
        public const int CurrentSchemaVersion = 6;

        private readonly ISaveFileStore _store;
        private readonly Func<long> _nowUnixMs;
        private readonly IReadOnlyList<ISaveMigration> _migrations;

        public event Action<int> Saved;

        public SaveService(
            ISaveFileStore store,
            Func<long> nowUnixMs = null,
            IReadOnlyList<ISaveMigration> migrations = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _nowUnixMs = nowUnixMs ?? (() => 0L);
            _migrations = migrations ?? SaveMigrations.All;
        }

        public bool HasSave => _store.Exists();

        /// <summary>
        /// Deviation from SPEC-save-load.md §5.1's literal `void Save(GameState state)`
        /// signature: the envelope's `ticksPerGameDay` field (§4.2) must come from
        /// BalanceConfig.TicksPerGameDay "at write time", but neither the spec'd Save
        /// signature nor the SaveService constructor carries a BalanceConfig anywhere.
        /// Without it, Test 2's canonical fixture text (which pins "ticksPerGameDay": 8)
        /// is unreachable. Adding a required cfg parameter here — symmetric with Load's
        /// own cfg parameter — is the minimal fix; logged in the phase report.
        /// </summary>
        public void Save(GameState state, BalanceConfig cfg)
        {
            var env = new SaveEnvelope
            {
                SchemaVersion = CurrentSchemaVersion,
                SavedAtUnixMs = _nowUnixMs(),
                TicksPerGameDay = cfg?.TicksPerGameDay ?? 0,
                State = state,
            };

            JsonValue root = SaveCodec.Write(env);
            string text = JsonWriter.Write(root, pretty: true);
            _store.WriteAtomic(text);

            Saved?.Invoke(text.Length);
        }

        void ISaveService.Save(GameState state) => Save(state, null);

        public LoadResult Load(BalanceConfig cfg, IReadOnlyCollection<string> knownTopicIds, IReadOnlyCollection<string> knownGearIds = null, IReadOnlyCollection<string> knownEventIds = null, IReadOnlyCollection<string> knownMilestoneIds = null, IReadOnlyCollection<string> knownHustleIds = null)
        {
            if (!_store.Exists())
            {
                return new LoadResult(SaveLoadOutcome.NoSaveFound, null, -1, null, null, null);
            }

            string text;
            try
            {
                text = _store.Read();
            }
            catch (IOException ex)
            {
                return Corrupt($"io: {ex.Message}", -1);
            }

            JsonValue root;
            try
            {
                root = JsonParser.Parse(text);
            }
            catch (SaveFormatException ex)
            {
                return Corrupt($"parse: {ex.Message}", -1);
            }

            if (root.Kind != JsonKind.Object)
            {
                return Corrupt("invalid: root is not an object", -1);
            }

            int version;
            if (root.TryGet("schemaVersion", out JsonValue svNode))
            {
                try
                {
                    version = svNode.AsInt();
                }
                catch (SaveFormatException)
                {
                    return Corrupt("bad schemaVersion", -1);
                }
            }
            else
            {
                version = 0;
            }

            int originalVersion = version;

            if (version > CurrentSchemaVersion)
            {
                string backup = _store.MoveToBackup();
                return new LoadResult(
                    SaveLoadOutcome.RecoveredFromFutureVersion,
                    null,
                    originalVersion,
                    null,
                    backup,
                    $"schemaVersion {originalVersion} is newer than supported version {CurrentSchemaVersion}");
            }

            while (version < CurrentSchemaVersion)
            {
                ISaveMigration migration = null;
                foreach (ISaveMigration m in _migrations)
                {
                    if (m.FromVersion == version) { migration = m; break; }
                }

                if (migration == null)
                {
                    return Corrupt($"no migration from v{version}", originalVersion);
                }

                try
                {
                    root = migration.Migrate(root);
                }
                catch (Exception ex)
                {
                    return Corrupt($"migration v{version}->{version + 1}: {ex.Message}", originalVersion);
                }

                version++;
            }

            // SPEC-economy-migration.md §5: drain and strip the single-frame
            // "__migrationNotices" carrier BEFORE SaveCodec.Read — it never reaches the
            // codec, never reaches GameState, and never reaches a written file.
            var migrationWarnings = new List<string>();
            if (root.Kind == JsonKind.Object && root.TryGet("__migrationNotices", out JsonValue notices) && notices.Kind == JsonKind.Array)
            {
                foreach (JsonValue n in notices.Items) migrationWarnings.Add(n.AsString());
            }
            if (root.Kind == JsonKind.Object) root.Remove("__migrationNotices");

            SaveEnvelope env;
            try
            {
                env = SaveCodec.Read(root);
            }
            catch (SaveFormatException ex)
            {
                return Corrupt($"bind: {ex.Message}", originalVersion);
            }

            string hardFailure = HardValidate(env.State, cfg);
            if (hardFailure != null)
            {
                return Corrupt($"invalid: {hardFailure}", originalVersion);
            }

            var warnings = new List<string>(migrationWarnings);
            SoftValidateAndRepair(env, cfg, knownTopicIds, knownGearIds, knownEventIds, knownMilestoneIds, knownHustleIds, warnings);

            foreach (ContentPiece piece in env.State.Posts)
            {
                piece.TickLikes = LikeCurve.SplitTicks(piece.DailyLikes, cfg.TicksPerGameDay);
            }
            env.State.SchemaVersion = CurrentSchemaVersion;

            return new LoadResult(SaveLoadOutcome.Loaded, env.State, originalVersion, warnings, null, null, env.SavedAtUnixMs);
        }

        private LoadResult Corrupt(string reason, int loadedFromVersion)
        {
            string backup = _store.MoveToBackup();
            return new LoadResult(SaveLoadOutcome.RecoveredFromCorruption, null, loadedFromVersion, null, backup, reason);
        }

        private static string HardValidate(GameState state, BalanceConfig cfg)
        {
            if (state.Followers < 0) return "followers < 0";
            if (state.NextPostIndex < 0) return "nextPostIndex < 0";
            if (state.ClockTotalTicks < 0) return "clockTotalTicks < 0";
            if (state.Cash < 0) return "cash < 0";

            var seenPostIndexes = new HashSet<int>();
            foreach (ContentPiece p in state.Posts)
            {
                if (!seenPostIndexes.Add(p.PostIndex))
                {
                    return $"duplicate postIndex {p.PostIndex}";
                }
                if (p.DailyLikes == null || p.DailyLikes.Length < cfg.PostLifetimeDays)
                {
                    return $"dailyLikes shorter than PostLifetimeDays for post {p.PostIndex}";
                }
            }
            return null;
        }

        private static void SoftValidateAndRepair(
            SaveEnvelope env,
            BalanceConfig cfg,
            IReadOnlyCollection<string> knownTopicIds,
            IReadOnlyCollection<string> knownGearIds,
            IReadOnlyCollection<string> knownEventIds,
            IReadOnlyCollection<string> knownMilestoneIds,
            IReadOnlyCollection<string> knownHustleIds,
            List<string> warnings)
        {
            GameState state = env.State;

            foreach (ContentPiece p in state.Posts)
            {
                if (knownTopicIds != null && !knownTopicIds.Contains(p.TopicId))
                {
                    warnings.Add($"unknown-topic-id:{p.TopicId}@post{p.PostIndex}");
                }

                // S17 (SPEC-events.md §6.4): a bad boost percent is cosmetic, never corrupting.
                if (p.BoostBonusPercent < GameState.BoostPercentMin || p.BoostBonusPercent > GameState.BoostPercentMax)
                {
                    int oldBoost = p.BoostBonusPercent;
                    p.BoostBonusPercent = Math.Max(GameState.BoostPercentMin, Math.Min(GameState.BoostPercentMax, oldBoost));
                    warnings.Add($"boost-percent-clamped@post{p.PostIndex}");
                }

                if (p.DailyLikes != null && p.DailyLikes.Length > cfg.PostLifetimeDays)
                {
                    warnings.Add($"daily-likes-too-long@post{p.PostIndex}");
                }

                int maxDays = p.DailyLikes?.Length ?? 0;
                if (p.DaysCompleted < 0 || p.DaysCompleted > maxDays)
                {
                    p.DaysCompleted = Math.Max(0, Math.Min(p.DaysCompleted, maxDays));
                    warnings.Add($"days-completed-clamped@post{p.PostIndex}");
                }

                if (p.PendingCashMicros < 0 || p.PendingCashMicros > 999_999)
                {
                    p.PendingCashMicros = Math.Max(0, Math.Min(p.PendingCashMicros, 999_999));
                    warnings.Add($"pending-cash-micros-clamped@post{p.PostIndex}");
                }

                // S12 (SPEC-trends.md §6.4): a bad trend bonus is cosmetic, never corrupting.
                if (p.TrendBonusLikes < 0)
                {
                    p.TrendBonusLikes = 0;
                    warnings.Add($"trend-bonus-negative@post{p.PostIndex}");
                }
                // S13: trend bonus can never exceed the post's own total.
                else if (p.TrendBonusLikes > p.TotalLikesTarget)
                {
                    p.TrendBonusLikes = p.TotalLikesTarget;
                    warnings.Add($"trend-bonus-exceeds-total@post{p.PostIndex}");
                }

                // S24 (SPEC-content-scores.md §5.1, soft, repair): production/engagement
                // outside 1..10 -> clamp, warn. Unknown formatId needs no repair --
                // FormatCatalog.WeightsFor falls back to Balanced (S9 inert-id semantics).
                if (p.Production < 1 || p.Production > 10)
                {
                    p.Production = Math.Max(1, Math.Min(10, p.Production));
                    warnings.Add($"post-score-repaired@post{p.PostIndex}");
                }
                if (p.Engagement < 1 || p.Engagement > 10)
                {
                    p.Engagement = Math.Max(1, Math.Min(10, p.Engagement));
                    warnings.Add($"post-score-repaired@post{p.PostIndex}");
                }
            }

            // S10: duplicate gear id -> dedupe, first occurrence wins.
            var seenGearIds = new HashSet<string>();
            var dedupedGearIds = new List<string>();
            foreach (string id in state.OwnedGearIds)
            {
                if (!seenGearIds.Add(id))
                {
                    warnings.Add($"duplicate-gear-id:{id}");
                    continue;
                }
                dedupedGearIds.Add(id);
            }
            state.OwnedGearIds = dedupedGearIds;

            // S9: unknown gear id -> keep verbatim, warn. Mirrors S1 exactly.
            if (knownGearIds != null)
            {
                foreach (string id in state.OwnedGearIds)
                {
                    if (!knownGearIds.Contains(id))
                    {
                        warnings.Add($"unknown-gear-id:{id}");
                    }
                }
            }

            if (knownTopicIds != null)
            {
                foreach (string id in state.RecentTopicIds)
                {
                    if (!knownTopicIds.Contains(id))
                    {
                        warnings.Add($"unknown-topic-id-in-history:{id}");
                    }
                }
            }

            int maxPostIndex = -1;
            foreach (ContentPiece p in state.Posts)
            {
                if (p.PostIndex > maxPostIndex) maxPostIndex = p.PostIndex;
            }
            if (maxPostIndex >= 0 && state.NextPostIndex <= maxPostIndex)
            {
                int old = state.NextPostIndex;
                state.NextPostIndex = maxPostIndex + 1;
                warnings.Add($"next-post-index-repaired:{old}->{state.NextPostIndex}");
            }

            if (env.TicksPerGameDay != 0 && env.TicksPerGameDay != cfg.TicksPerGameDay)
            {
                warnings.Add($"ticks-per-day-changed:{env.TicksPerGameDay}->{cfg.TicksPerGameDay}");
            }

            if (env.SavedAtUnixMs == 0)
            {
                warnings.Add("saved-at-unknown");
            }

            if (state.RecentTopicIds.Count > cfg.TopicHistoryLength)
            {
                int old = state.RecentTopicIds.Count;
                state.RecentTopicIds.RemoveRange(cfg.TopicHistoryLength, state.RecentTopicIds.Count - cfg.TopicHistoryLength);
                warnings.Add($"history-trimmed:{old}->{state.RecentTopicIds.Count}");
            }

            // S14 (SPEC-events.md §6.4): a pending event referencing an unknown id ->
            // clear it, warn. Mirrors S1/S9 exactly.
            if (knownEventIds != null && state.PendingEventId != "" && !knownEventIds.Contains(state.PendingEventId))
            {
                warnings.Add($"unknown-event-id:{state.PendingEventId}");
                state.PendingEventId = "";
            }

            // S15: a bad next-post boost is cosmetic, never corrupting.
            if (state.NextPostReachBonusPercent < GameState.BoostPercentMin || state.NextPostReachBonusPercent > GameState.BoostPercentMax)
            {
                int oldBoost = state.NextPostReachBonusPercent;
                state.NextPostReachBonusPercent = Math.Max(GameState.BoostPercentMin, Math.Min(GameState.BoostPercentMax, oldBoost));
                warnings.Add($"next-post-boost-clamped:{oldBoost}->{state.NextPostReachBonusPercent}");
            }

            // S16: trim an oversized recent-event ring (structural bound), and warn on any
            // unknown id still inside it (kept verbatim — mirrors unknown-topic-id-in-history).
            if (state.RecentEventIds.Count > GameState.MaxRecentEventIds)
            {
                int old = state.RecentEventIds.Count;
                state.RecentEventIds.RemoveRange(GameState.MaxRecentEventIds, state.RecentEventIds.Count - GameState.MaxRecentEventIds);
                warnings.Add($"recent-events-trimmed:{old}->{state.RecentEventIds.Count}");
            }
            if (knownEventIds != null)
            {
                foreach (string id in state.RecentEventIds)
                {
                    if (!knownEventIds.Contains(id))
                    {
                        warnings.Add($"unknown-event-id-in-history:{id}");
                    }
                }
            }

            // No new hard rule: LastEventTick < EventTickNever is not corruption.
            if (state.LastEventTick < GameState.EventTickNever)
            {
                state.LastEventTick = GameState.EventTickNever;
                warnings.Add("last-event-tick-repaired");
            }

            // S18 (SPEC-milestones.md §6.5, soft, repair): duplicate id in
            // ClaimedMilestoneIds -> dedupe, first wins, warn. Mirrors S10.
            var seenMilestoneIds = new HashSet<string>();
            var dedupedMilestoneIds = new List<string>();
            foreach (string id in state.ClaimedMilestoneIds)
            {
                if (!seenMilestoneIds.Add(id))
                {
                    warnings.Add($"duplicate-milestone-id:{id}");
                    continue;
                }
                dedupedMilestoneIds.Add(id);
            }
            state.ClaimedMilestoneIds = dedupedMilestoneIds;

            // S19 (soft, warn only): unknown id in ClaimedMilestoneIds -> keep verbatim,
            // warn. Mirrors S9 — a milestone temporarily removed from the catalog and
            // later restored must not re-grant its cash.
            if (knownMilestoneIds != null)
            {
                foreach (string id in state.ClaimedMilestoneIds)
                {
                    if (!knownMilestoneIds.Contains(id))
                    {
                        warnings.Add($"unknown-milestone-id:{id}");
                    }
                }
            }

            // S20 (soft, repair): PendingMilestoneId != "" and unknown -> clear, warn.
            // Mirrors S14.
            if (knownMilestoneIds != null && state.PendingMilestoneId != "" && !knownMilestoneIds.Contains(state.PendingMilestoneId))
            {
                warnings.Add($"unknown-pending-milestone-id:{state.PendingMilestoneId}");
                state.PendingMilestoneId = "";
            }

            // S21 (soft, repair): PendingMilestoneId != "" but absent from
            // ClaimedMilestoneIds -> add it to claimed, warn. Invariant: pending ⊆
            // claimed. Repairing toward "claimed" is the entitlement-preserving
            // direction — it cannot cause a double payment (MilestoneService only
            // credits cash for a NEWLY claimed id inside Evaluate, never for one
            // already present in ClaimedMilestoneIds at construction).
            if (state.PendingMilestoneId != "" && !state.ClaimedMilestoneIds.Contains(state.PendingMilestoneId))
            {
                warnings.Add($"pending-milestone-not-claimed:{state.PendingMilestoneId}");
                state.ClaimedMilestoneIds.Add(state.PendingMilestoneId);
            }

            // S22 (SPEC-content-identity.md §5, soft, repair): a username that fails
            // STRUCTURAL validation (rules 1-4 only) -> reset to default, warn. Validated
            // against IdentityConfig.Default() (empty blocklist/reserved) deliberately —
            // the blocklist is NEVER re-run on load, so adding a word to the shipped
            // asset later can never silently rename an existing player.
            if (Game.Core.Identity.UsernameRules.Validate(state.Username, Game.Core.Identity.IdentityConfig.Default())
                != Game.Core.Identity.UsernameRejection.None)
            {
                state.Username = GameState.DefaultUsername;
                warnings.Add("username-repaired");
            }

            // S23 (soft, repair): a corrupt cooldown timestamp is cosmetic, never
            // corrupting. Mirrors S(LastEventTick)'s own pattern.
            if (state.LastUsernameChangeTick < GameState.UsernameNeverChanged)
            {
                state.LastUsernameChangeTick = GameState.UsernameNeverChanged;
                warnings.Add("last-username-change-repaired");
            }

            // S25/S26 (SPEC-content-mastery.md §7, soft, repair): xp out of [0,100000] ->
            // clamp, warn; duplicate topicId -> keep the LARGER xp, warn. An unknown
            // topicId is kept verbatim and is inert -- no warning (S9 semantics, never
            // destroy progress because an asset was renamed).
            var seenMasteryTopicIds = new HashSet<string>();
            var dedupedMastery = new List<TopicMastery>();
            foreach (TopicMastery tm in state.TopicMasteries)
            {
                if (tm.Xp < 0 || tm.Xp > 100000)
                {
                    tm.Xp = Math.Max(0, Math.Min(tm.Xp, 100000));
                    warnings.Add("mastery-xp-repaired");
                }

                if (!seenMasteryTopicIds.Add(tm.TopicId))
                {
                    warnings.Add($"duplicate-mastery-topic:{tm.TopicId}");
                    TopicMastery existing = dedupedMastery.Find(m => m.TopicId == tm.TopicId);
                    if (existing != null && tm.Xp > existing.Xp)
                    {
                        existing.Xp = tm.Xp;
                    }
                    continue;
                }
                dedupedMastery.Add(tm);
            }
            state.TopicMasteries = dedupedMastery;

            // S27 (soft, repair): a corrupt pivot-announcement timestamp is cosmetic,
            // never corrupting. Mirrors S23's own pattern.
            if (state.LastPivotAnnounceTick < GameState.PivotNeverAnnounced)
            {
                state.LastPivotAnnounceTick = GameState.PivotNeverAnnounced;
                warnings.Add("pivot-tick-repaired");
            }

            // --- SPEC-economy-migration.md §6: S17-S24, the v6 soft rules. ---

            // S17: billArrears < 0 -> clamp to 0.
            if (state.BillArrears < 0)
            {
                state.BillArrears = 0;
                warnings.Add("bill-arrears-clamped");
            }

            // S18: hustleTicksUsedToday outside [0, HustleConfig.MaxTicksPerDay] -> clamp.
            // NOTE (implementer finding, reported per dispatch brief): HustleConfig does
            // not exist yet (Spec B, not built this dispatch). SPEC-economy-time.md §7.4
            // cites the shipped design value (4 hustle-ticks/day) as the current cap, so
            // that literal stands in here; replace with HustleConfig.MaxTicksPerDay the
            // moment Spec B lands (SPEC-economy-income.md §5's ctor already threads a
            // HustleConfig through HustleService for exactly this).
            const int hustleMaxTicksPerDayPlaceholder = 4;
            if (state.HustleTicksUsedToday < 0 || state.HustleTicksUsedToday > hustleMaxTicksPerDayPlaceholder)
            {
                state.HustleTicksUsedToday = Math.Max(0, Math.Min(state.HustleTicksUsedToday, hustleMaxTicksPerDayPlaceholder));
                warnings.Add("hustle-ticks-clamped");
            }

            // S19: an unknown hustle id -> kept verbatim, warn (S9/ownedGearIds precedent
            // -- never destroy a record because an asset was renamed).
            if (knownHustleIds != null)
            {
                foreach (Game.Core.Economy.HustleRecord h in state.Hustles)
                {
                    if (!knownHustleIds.Contains(h.Id))
                    {
                        warnings.Add($"unknown-hustle-id:{h.Id}");
                    }
                }
            }

            // S20: lastBillDay > currentDay -> clamp to currentDay. The safety net for
            // R5's ticksPerGameDay fallback (SPEC-economy-migration.md §3.1) -- a wrong
            // derived day can only postpone rent, never eat it early; this pulls a
            // future-dated lastBillDay back to today.
            int currentDayForBill = cfg.TicksPerGameDay > 0 ? state.ClockTotalTicks / cfg.TicksPerGameDay : 0;
            if (state.LastBillDay > currentDayForBill)
            {
                int oldLastBillDay = state.LastBillDay;
                state.LastBillDay = currentDayForBill;
                warnings.Add($"bill-last-day-clamped:{oldLastBillDay}->{state.LastBillDay}");
            }

            // S21: consequenceUntilDay > currentDay + BillConfig.ConsequenceDays -> clamp.
            // NOTE (implementer finding, same class as S18): BillConfig doesn't exist yet
            // either. "Consequence week" names a 7-day span design-wide (Spec B); that
            // literal stands in here pending BillConfig.ConsequenceDays.
            const int consequenceDaysPlaceholder = 7;
            int consequenceCeiling = currentDayForBill + consequenceDaysPlaceholder;
            if (state.ConsequenceUntilDay != GameState.ConsequenceNever && state.ConsequenceUntilDay > consequenceCeiling)
            {
                state.ConsequenceUntilDay = consequenceCeiling;
                warnings.Add("consequence-until-clamped");
            }

            // S22: dayCashIn / dayCashOut < 0 -> clamp to 0.
            if (state.DayCashIn < 0)
            {
                state.DayCashIn = 0;
                warnings.Add("day-cash-clamped");
            }
            if (state.DayCashOut < 0)
            {
                state.DayCashOut = 0;
                warnings.Add("day-cash-clamped");
            }

            // S23: dayStartFollowers > followers -> clamp to followers. A negative
            // follower delta on the first summary after a hand-edit is cosmetic, not
            // corruption (SPEC-economy-time.md §9).
            if (state.DayStartFollowers > state.Followers)
            {
                state.DayStartFollowers = state.Followers;
                warnings.Add("day-start-followers-clamped");
            }

            // S24: budgetOutcomeIndex outside [-1, tier.OutcomePermille.Length-1] -> -1.
            // NOTE (implementer finding, same class as S18/S21): BudgetTierCatalog
            // doesn't exist yet (Spec A) -- there is no catalog to resolve a post's
            // budgetTierId to its real outcome-table length. This uses a documented
            // placeholder ceiling (a 3-entry outcome table, indices 0..2) instead of a
            // per-tier bound; replace with tier.OutcomePermille.Length - 1 the moment
            // Spec A's BudgetTierCatalog lands.
            const int budgetOutcomeIndexPlaceholderMax = 2;
            foreach (ContentPiece p in state.Posts)
            {
                if (p.BudgetOutcomeIndex < -1 || p.BudgetOutcomeIndex > budgetOutcomeIndexPlaceholderMax)
                {
                    p.BudgetOutcomeIndex = -1;
                    warnings.Add($"budget-outcome-unknown@post{p.PostIndex}");
                }
            }
        }
    }
}
