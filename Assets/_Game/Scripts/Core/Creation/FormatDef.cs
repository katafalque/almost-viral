using System.Collections.Generic;
using Game.Core.Scoring;

namespace Game.Core.Creation
{
    /// <summary>SPEC-content-creation.md §4.1. Pure mirror of FormatSO.</summary>
    public readonly struct FormatDef
    {
        public readonly string Id;
        public readonly FormatWeights Weights;

        /// <summary>Length 5, indexed by ScoreCategory. The Freshness entry MUST be 0 --
        /// only Production/Engagement carry bias (SPEC-content-scores.md §3.2).</summary>
        public readonly double[] CategoryBias;

        /// <summary>SPEC-economy-costs.md §2.1: appended-optional (the TopicDef
        /// precedent) so every existing `new FormatDef(...)` call site compiles
        /// unchanged. $0 for Vlog -- the anti-softlock floor.</summary>
        public readonly long BaseCostCash;

        public FormatDef(string id, FormatWeights weights, double[] categoryBias, long baseCostCash = 0)
        {
            Id = id;
            Weights = weights;
            CategoryBias = categoryBias;
            BaseCostCash = baseCostCash;
        }

        /// <summary>Balanced weights, zero bias, $0 cost -- used for an unrecognized/empty formatId.</summary>
        public static FormatDef Fallback => new FormatDef("", FormatWeights.Balanced, new double[5], 0);
    }

    /// <summary>SPEC-content-creation.md §4.1.</summary>
    public sealed class FormatCatalog
    {
        private readonly Dictionary<string, FormatDef> _byId = new Dictionary<string, FormatDef>();
        private readonly List<FormatDef> _all = new List<FormatDef>();

        public FormatCatalog(IEnumerable<FormatDef> defs)
        {
            foreach (FormatDef def in defs)
            {
                _byId[def.Id] = def;
                _all.Add(def);
            }
        }

        public IReadOnlyList<FormatDef> All => _all;

        public bool TryGet(string id, out FormatDef def) => _byId.TryGetValue(id, out def);

        /// <summary>"" / unknown -> Balanced (S9 inert-id semantics).</summary>
        public FormatWeights WeightsFor(string formatId)
        {
            if (!string.IsNullOrEmpty(formatId) && _byId.TryGetValue(formatId, out FormatDef def))
            {
                return def.Weights;
            }
            return FormatWeights.Balanced;
        }
    }
}
