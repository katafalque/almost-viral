using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Pure, stateless, allocation-light. Shares no RNG stream with posts (SPEC-trends.md §1.4).
    /// The trend sequence for a (seed, cycleIndex) pair is a pure function of the catalog's
    /// topic id LIST ORDER, not just membership — reordering TopicCatalogSO changes future
    /// trends for existing saves (nothing historical is affected; see §1.5/§1.6).
    /// </summary>
    public static class TrendSelector
    {
        /// <summary>
        /// Deliberately distinct multipliers from PublishPost's post-seed formula
        /// (0x9E3779B97F4A7C15 / 0xD1B54A32D192ED03) so a cycle stream can never alias a
        /// post stream. See SPEC-trends.md §1.4.
        /// </summary>
        public static ulong CycleSeed(int gameSeed, int cycleIndex)
        {
            return (ulong)gameSeed * 0xA24BAED4963EE407UL
                 + (ulong)(cycleIndex + 1) * 0x9FB21C651E98DF25UL;
        }

        /// <summary>
        /// Picks the trending topic for a single cycle: weighted-random over every topic
        /// except <paramref name="excludeTopicId"/>, unless excluding would eliminate every
        /// candidate (n==1), in which case the exclusion is dropped (SPEC-trends.md §1.7).
        /// Makes exactly one NextDouble() draw against a cycle-local, one-shot
        /// DeterministicRng — never touches any post's RNG stream.
        /// </summary>
        public static string PickForCycle(
            int gameSeed,
            int cycleIndex,
            IReadOnlyList<string> topicIds,
            TrendConfig cfg,
            string excludeTopicId)
        {
            int candidateCount = 0;
            for (int i = 0; i < topicIds.Count; i++)
            {
                if (topicIds[i] != excludeTopicId) candidateCount++;
            }

            bool exclusionDropped = candidateCount == 0;
            if (exclusionDropped) candidateCount = topicIds.Count;
            if (candidateCount == 0) return null;

            double totalWeight = 0.0;
            for (int i = 0; i < topicIds.Count; i++)
            {
                if (!exclusionDropped && topicIds[i] == excludeTopicId) continue;
                totalWeight += WeightOf(topicIds[i], cfg);
            }

            var rng = new DeterministicRng(CycleSeed(gameSeed, cycleIndex));
            double u = rng.NextDouble();
            double target = u * totalWeight;

            double acc = 0.0;
            string last = null;
            for (int i = 0; i < topicIds.Count; i++)
            {
                string id = topicIds[i];
                if (!exclusionDropped && id == excludeTopicId) continue;

                acc += WeightOf(id, cfg);
                last = id;
                if (target < acc) return id;
            }

            return last; // float guard; unreachable for u < 1
        }

        /// <summary>Walks cycles 0..cycleIndex honouring the no-immediate-repeat chain. O(cycleIndex).</summary>
        public static string TrendForCycle(
            int gameSeed,
            int cycleIndex,
            IReadOnlyList<string> topicIds,
            TrendConfig cfg)
        {
            if (topicIds == null || topicIds.Count == 0) return null;

            string current = null;
            for (int c = 0; c <= cycleIndex; c++)
            {
                current = PickForCycle(gameSeed, c, topicIds, cfg, current);
            }
            return current;
        }

        private static double WeightOf(string topicId, TrendConfig cfg)
        {
            if (cfg.Weights != null)
            {
                for (int i = 0; i < cfg.Weights.Length; i++)
                {
                    if (cfg.Weights[i].TopicId == topicId) return cfg.Weights[i].Weight;
                }
            }
            return cfg.DefaultTopicWeight;
        }
    }
}
