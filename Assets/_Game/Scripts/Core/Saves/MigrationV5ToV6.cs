using System;
using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>
    /// v5 -&gt; v6 (SPEC-economy-migration.md §3): removes "energy" (converting any
    /// banked value into a one-time cash gift), adds Spec B's bill/hustle scalars +
    /// the "hustles" array, Spec C's day-ledger scalars, and Spec A/B's post-tail
    /// keys. MigrationV2ToV3 is NOT touched — it keeps writing energy = -1; it is v6
    /// that removes the key. The historical sentinel now lives as a private constant
    /// on MigrationV2ToV3 (GameState.EnergyUnset no longer exists once Spec C's field
    /// deletion lands).
    /// </summary>
    public sealed class MigrationV5ToV6 : ISaveMigration
    {
        public int FromVersion => 5;

        /// <summary>SPEC-content-pacing §2: TicksPerGameDay is a frozen project
        /// invariant. Used only when the envelope reports 0 (v0-origin files).</summary>
        internal const int AssumedTicksPerGameDay = 8;

        /// <summary>Deviation (implementer finding, this dispatch): the spec's own §3
        /// pseudocode declares GiftFor/MaxGiftCash `internal`, but Game.Core has no
        /// InternalsVisibleTo to Game.Tests (the same defect class EventService.cs
        /// already documents and worked around by making a member public instead of
        /// internal) — test 2 (Migration_V5ToV6_GiftAtEveryLevel) calls GiftFor
        /// directly and cannot compile against an internal member from another
        /// assembly. Widened to public, same precedent.</summary>
        public const long MaxGiftCash = 20;

        /// <summary>banked, clamped to [0,100] (the shipped EnergyConfig.MaxEnergy
        /// ceiling), integer-divided by 5. Ceiling $20 by construction; asserted
        /// against GiftFor(int.MaxValue) so the constant cannot drift from the
        /// formula (test 2).</summary>
        public static long GiftFor(int bankedEnergy)
        {
            int clamped = Math.Max(0, Math.Min(100, bankedEnergy));
            return clamped / 5;
        }

        public JsonValue Migrate(JsonValue root)
        {
            root["schemaVersion"] = JsonValue.Int(6);

            JsonValue state = root["state"];

            // --- the gift, before anything else touches cash ---
            int banked = state.TryGet("energy", out JsonValue energyVal) ? energyVal.AsInt() : 0;
            long gift = GiftFor(banked);
            if (gift > 0)
            {
                state["cash"] = JsonValue.Int(state["cash"].AsLong() + gift);
            }
            state.Remove("energy");
            if (gift > 0)
            {
                MarkGift(root, gift);
            }

            // --- Spec B (R5: existing players get a fresh grace week) ---
            int tpd = root.TryGet("ticksPerGameDay", out JsonValue tpdVal) && tpdVal.AsInt() > 0
                ? tpdVal.AsInt()
                : AssumedTicksPerGameDay;
            int clockTotalTicks = state.TryGet("clockTotalTicks", out JsonValue cttVal) ? cttVal.AsInt() : 0;
            int currentDay = Math.Max(0, clockTotalTicks) / tpd;

            if (!state.TryGet("billArrears", out _)) state["billArrears"] = JsonValue.Int(0);
            if (!state.TryGet("lastBillDay", out _)) state["lastBillDay"] = JsonValue.Int(currentDay);
            if (!state.TryGet("consequenceUntilDay", out _)) state["consequenceUntilDay"] = JsonValue.Int(-1);
            if (!state.TryGet("hustleTicksUsedToday", out _)) state["hustleTicksUsedToday"] = JsonValue.Int(0);
            if (!state.TryGet("hustles", out _)) state["hustles"] = JsonValue.Array();

            // --- Spec C ---
            if (!state.TryGet("dayCashIn", out _)) state["dayCashIn"] = JsonValue.Int(0);
            if (!state.TryGet("dayCashOut", out _)) state["dayCashOut"] = JsonValue.Int(0);
            if (!state.TryGet("dayStartFollowers", out _))
            {
                int followers = state.TryGet("followers", out JsonValue fVal) ? fVal.AsInt() : 0;
                state["dayStartFollowers"] = JsonValue.Int(followers);
            }

            // --- Spec A + B post keys (belt-and-braces, the MigrationV3ToV4 precedent) ---
            if (state.TryGet("posts", out JsonValue posts) && posts.Kind == JsonKind.Array)
            {
                foreach (JsonValue p in posts.Items)
                {
                    if (!p.TryGet("budgetTierId", out _)) p["budgetTierId"] = JsonValue.Str("");
                    if (!p.TryGet("budgetOutcomeIndex", out _)) p["budgetOutcomeIndex"] = JsonValue.Int(-1);
                    if (!p.TryGet("wasConsequenceWeek", out _)) p["wasConsequenceWeek"] = JsonValue.Bool(false);
                }
            }

            return root;
        }

        /// <summary>Writes nothing to the save. Stashes the value on the envelope-level
        /// "__migrationNotices" array (a single-frame carrier) — SaveService.Load drains
        /// and strips it between the migration loop and SaveCodec.Read (§5).</summary>
        private static void MarkGift(JsonValue root, long gift)
        {
            if (!root.TryGet("__migrationNotices", out JsonValue notices) || notices.Kind != JsonKind.Array)
            {
                notices = JsonValue.Array();
                root["__migrationNotices"] = notices;
            }
            notices.Add(JsonValue.Str(SaveWarnings.EnergyGift(gift)));
        }
    }
}
