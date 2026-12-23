using System.Collections.Generic;

namespace Game.Core.Economy
{
    /// <summary>SPEC-economy-income.md §2.1. A single side hustle. MaxUses == 0 means
    /// unlimited; PayLadder empty means flat Pay, else PayLadder[use index] (finite
    /// hustles). MinFollowers/MaxFollowers: 0 == unbounded (EventDef.cs precedent).
    /// FlavorLineCount is the Phase-3 flavor-copy SLOT COUNT -- the strings themselves
    /// are Data/Presentation's job, not Core's.</summary>
    public sealed class HustleDef
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly int Ticks;
        public readonly long Pay;
        public readonly int MaxUses;
        public readonly long[] PayLadder;
        public readonly int MinFollowers;
        public readonly int MaxFollowers;
        public readonly int FlavorLineCount;

        public HustleDef(string id, string displayName, int ticks, long pay, int maxUses,
            long[] payLadder, int minFollowers, int maxFollowers, int flavorLineCount)
        {
            Id = id;
            DisplayName = displayName;
            Ticks = ticks;
            Pay = pay;
            MaxUses = maxUses;
            PayLadder = payLadder ?? System.Array.Empty<long>();
            MinFollowers = minFollowers;
            MaxFollowers = maxFollowers;
            FlavorLineCount = flavorLineCount;
        }
    }

    /// <summary>SPEC-economy-income.md §2.1.</summary>
    public sealed class HustleCatalog
    {
        private readonly Dictionary<string, HustleDef> _byId = new Dictionary<string, HustleDef>();
        private readonly List<HustleDef> _all = new List<HustleDef>();

        public HustleCatalog(IEnumerable<HustleDef> defs)
        {
            foreach (HustleDef def in defs)
            {
                _byId[def.Id] = def;
                _all.Add(def);
            }
        }

        public bool TryGet(string id, out HustleDef def) => _byId.TryGetValue(id, out def);

        public IReadOnlyList<HustleDef> All => _all;
    }
}
