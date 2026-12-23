using System.Collections.Generic;

namespace Game.Core.Creation
{
    /// <summary>SPEC-content-creation.md §4.4. Pure mirror of OpportunityCardSO.</summary>
    public sealed class OpportunityCardDef
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string BodyText;
        public readonly float Weight;
        public readonly OpportunityTrigger Triggers;

        /// <summary>"" == any.</summary>
        public readonly string RequiredFormatId;

        /// <summary>0 == unbounded (mirrors EventDef.cs).</summary>
        public readonly int MinFollowers;
        public readonly int MaxFollowers;

        /// <summary>Length 5, indexed by ScoreCategory. The Freshness entry MUST be 0
        /// (validated) -- Concept decides Freshness, cards can never touch it.</summary>
        public readonly int[] CategoryDelta;

        /// <summary>-50..100 (mirrors GameState.BoostPercentMin/Max).</summary>
        public readonly int ReachPercent;

        public readonly bool IsSkip;

        public OpportunityCardDef(
            string id,
            string title,
            string bodyText,
            float weight,
            OpportunityTrigger triggers,
            string requiredFormatId,
            int minFollowers,
            int maxFollowers,
            int[] categoryDelta,
            int reachPercent,
            bool isSkip)
        {
            Id = id;
            Title = title;
            BodyText = bodyText;
            Weight = weight;
            Triggers = triggers;
            RequiredFormatId = requiredFormatId ?? "";
            MinFollowers = minFollowers;
            MaxFollowers = maxFollowers;
            CategoryDelta = categoryDelta;
            ReachPercent = reachPercent;
            IsSkip = isSkip;
        }
    }

    /// <summary>SPEC-content-creation.md §4.4. Shaped exactly like EventCatalog.</summary>
    public sealed class OpportunityCardCatalog
    {
        private readonly List<OpportunityCardDef> _all = new List<OpportunityCardDef>();
        private readonly Dictionary<string, OpportunityCardDef> _byId = new Dictionary<string, OpportunityCardDef>();

        public OpportunityCardCatalog(IEnumerable<OpportunityCardDef> defs)
        {
            foreach (OpportunityCardDef def in defs)
            {
                _all.Add(def);
                _byId[def.Id] = def;
            }
        }

        public IReadOnlyList<OpportunityCardDef> All => _all;

        public bool TryGet(string id, out OpportunityCardDef def) => _byId.TryGetValue(id, out def);
    }
}
