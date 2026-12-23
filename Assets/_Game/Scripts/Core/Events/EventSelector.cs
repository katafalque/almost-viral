using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>SPEC-events.md §4: pure, stateless, allocation-light. Each roll builds
    /// its own one-shot DeterministicRng and draws at most two NextDouble()s: u_fire,
    /// then (only if it fires) u_pick. RollSeed's three multipliers are deliberately
    /// distinct from PublishPostInternal's post-seed formula (0x9E3779B97F4A7C15 /
    /// 0xD1B54A32D192ED03) and TrendSelector.CycleSeed's (0xA24BAED4963EE407 /
    /// 0x9FB21C651E98DF25) so an event roll can never alias either stream. See §4.3 for
    /// the catalog-order dependency this class relies on (mirrored on EventCatalog).</summary>
    public static class EventSelector
    {
        public static ulong RollSeed(int gameSeed, EventTrigger trigger, int key)
        {
            return (ulong)gameSeed * 0xC2B2AE3D27D4EB4FUL
                 + (ulong)(key + 1) * 0x165667B19E3779F9UL
                 + (ulong)((int)trigger + 1) * 0x27D4EB2F165667C5UL;
        }

        public static bool WouldFire(double u, EventTrigger trigger, EventConfig cfg)
        {
            double chance = trigger == EventTrigger.AfterPublish ? cfg.PublishTriggerChance : cfg.DayTriggerChance;
            return u < chance;
        }

        /// <summary>Filters by trigger mask + follower band, then excludes recent ids —
        /// unless the exclusion would empty the pool, in which case it is dropped
        /// (SPEC-events.md §4.5, the SPEC-trends.md §1.7 rule generalised).</summary>
        public static List<EventDef> Eligible(
            IReadOnlyList<EventDef> catalogInOrder,
            EventTrigger trigger,
            int followers,
            IReadOnlyList<string> recentEventIds)
        {
            EventTriggerMask flag = trigger == EventTrigger.AfterPublish ? EventTriggerMask.AfterPublish : EventTriggerMask.OnDayChange;

            var withoutExclusion = new List<EventDef>();
            var withExclusion = new List<EventDef>();

            for (int i = 0; i < catalogInOrder.Count; i++)
            {
                EventDef def = catalogInOrder[i];
                if ((def.Triggers & flag) == 0) continue;
                if (followers < def.MinFollowers) continue;
                if (def.MaxFollowers != 0 && followers > def.MaxFollowers) continue;

                withoutExclusion.Add(def);

                bool isRecent = false;
                if (recentEventIds != null)
                {
                    for (int r = 0; r < recentEventIds.Count; r++)
                    {
                        if (recentEventIds[r] == def.Id) { isRecent = true; break; }
                    }
                }
                if (!isRecent) withExclusion.Add(def);
            }

            return withExclusion.Count > 0 ? withExclusion : withoutExclusion;
        }

        public static EventDef PickByWeight(double u, IReadOnlyList<EventDef> eligible)
        {
            if (eligible == null || eligible.Count == 0) return null;

            double totalWeight = 0.0;
            for (int i = 0; i < eligible.Count; i++) totalWeight += eligible[i].Weight;

            double target = u * totalWeight;
            double acc = 0.0;
            EventDef last = null;
            for (int i = 0; i < eligible.Count; i++)
            {
                acc += eligible[i].Weight;
                last = eligible[i];
                if (target < acc) return eligible[i];
            }

            return last; // float guard; unreachable for u < 1
        }

        /// <summary>WouldFire ∘ Eligible ∘ PickByWeight over one DeterministicRng. Returns
        /// null on no-fire or an empty eligible pool.</summary>
        public static EventDef Roll(
            int gameSeed,
            EventTrigger trigger,
            int key,
            IReadOnlyList<EventDef> catalogInOrder,
            EventConfig cfg,
            int followers,
            IReadOnlyList<string> recentEventIds)
        {
            var rng = new DeterministicRng(RollSeed(gameSeed, trigger, key));
            double uFire = rng.NextDouble();
            if (!WouldFire(uFire, trigger, cfg)) return null;

            List<EventDef> pool = Eligible(catalogInOrder, trigger, followers, recentEventIds);
            if (pool.Count == 0) return null;

            double uPick = rng.NextDouble();
            return PickByWeight(uPick, pool);
        }
    }
}
