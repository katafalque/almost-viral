using System.Collections.Generic;

namespace Game.Core.Creation
{
    /// <summary>
    /// SPEC-content-creation.md §4.4. Pure, stateless. Eligible filters the catalog (in
    /// list order) by trigger/format/follower-window/history; DrawWithoutReplacement is
    /// the weighted-pick-without-replacement helper (the same pattern TrendSelector/
    /// EventSelector already use, generalised to remove the chosen candidate between draws).
    /// </summary>
    public static class OpportunityCardSelector
    {
        /// <summary>Trigger mask satisfied (all of def.Triggers' set bits present in
        /// active) AND format match (RequiredFormatId "" or equal) AND follower window
        /// AND not IsSkip AND id not in recentCardIds -- unless the history exclusion
        /// would empty the pool, in which case it stays (mirrors SPEC-trends.md §1.7 /
        /// SPEC-events.md §4.5's exclusion-drop rule, generalised the same way).</summary>
        public static List<OpportunityCardDef> Eligible(
            IReadOnlyList<OpportunityCardDef> catalogInOrder,
            OpportunityTrigger active,
            string formatId,
            int followers,
            IReadOnlyList<string> recentCardIds)
        {
            var withoutExclusion = new List<OpportunityCardDef>();
            var withExclusion = new List<OpportunityCardDef>();

            for (int i = 0; i < catalogInOrder.Count; i++)
            {
                OpportunityCardDef def = catalogInOrder[i];
                if (def.IsSkip) continue;
                if ((def.Triggers & active) != def.Triggers) continue;
                if (!string.IsNullOrEmpty(def.RequiredFormatId) && def.RequiredFormatId != formatId) continue;
                if (followers < def.MinFollowers) continue;
                if (def.MaxFollowers != 0 && followers > def.MaxFollowers) continue;

                withoutExclusion.Add(def);

                bool isRecent = false;
                if (recentCardIds != null)
                {
                    for (int r = 0; r < recentCardIds.Count; r++)
                    {
                        if (recentCardIds[r] == def.Id) { isRecent = true; break; }
                    }
                }
                if (!isRecent) withExclusion.Add(def);
            }

            return withExclusion.Count > 0 ? withExclusion : withoutExclusion;
        }

        /// <summary>Weighted pick without replacement. Pool &lt; count draws what exists
        /// (never throws, mirrors TrendSelector's candidates.Count == 0 grace).</summary>
        public static List<OpportunityCardDef> DrawWithoutReplacement(ulong seed, IReadOnlyList<OpportunityCardDef> pool, int count)
        {
            var remaining = new List<OpportunityCardDef>(pool);
            var picked = new List<OpportunityCardDef>();
            if (remaining.Count == 0 || count <= 0) return picked;

            var rng = new DeterministicRng(seed);
            int n = count < remaining.Count ? count : remaining.Count;

            for (int k = 0; k < n; k++)
            {
                double totalWeight = 0.0;
                for (int i = 0; i < remaining.Count; i++) totalWeight += remaining[i].Weight;

                double u = rng.NextDouble();
                double target = u * totalWeight;

                double acc = 0.0;
                int chosenIndex = remaining.Count - 1;
                for (int i = 0; i < remaining.Count; i++)
                {
                    acc += remaining[i].Weight;
                    if (target < acc) { chosenIndex = i; break; }
                }

                picked.Add(remaining[chosenIndex]);
                remaining.RemoveAt(chosenIndex);
            }

            return picked;
        }
    }
}
