using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Built from GearDefs at bootstrap. See SPEC-money-gear.md §4.1.</summary>
    public sealed class GearCatalog
    {
        private readonly Dictionary<string, GearDef> _byId = new Dictionary<string, GearDef>();
        private readonly Dictionary<string, List<GearDef>> _tiersByLine = new Dictionary<string, List<GearDef>>();
        private readonly List<string> _lineIds = new List<string>();
        private readonly List<string> _allIds = new List<string>();

        public GearCatalog(IEnumerable<GearDef> defs)
        {
            foreach (GearDef def in defs)
            {
                _byId[def.Id] = def;
                _allIds.Add(def.Id);

                if (!_tiersByLine.TryGetValue(def.LineId, out List<GearDef> tiers))
                {
                    tiers = new List<GearDef>();
                    _tiersByLine[def.LineId] = tiers;
                    _lineIds.Add(def.LineId);
                }
                tiers.Add(def);
            }

            foreach (List<GearDef> tiers in _tiersByLine.Values)
            {
                tiers.Sort((a, b) => a.Tier.CompareTo(b.Tier));
            }
        }

        public bool TryGet(string gearId, out GearDef def) => _byId.TryGetValue(gearId, out def);

        public IReadOnlyList<string> LineIds => _lineIds;

        public IReadOnlyList<GearDef> TiersOf(string lineId)
        {
            return _tiersByLine.TryGetValue(lineId, out List<GearDef> tiers)
                ? tiers
                : System.Array.Empty<GearDef>();
        }

        public IReadOnlyList<string> AllIds => _allIds;
    }
}
