using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>SPEC-milestones.md §4.1: sorted ascending by FollowerThreshold (ties
    /// broken by ordinal Id) at construction — authoring order never affects
    /// behaviour, mirroring EventCatalog's own defensive-sort spirit but explicit
    /// here since Evaluate's early-out (§4.2) depends on ascending order.</summary>
    public sealed class MilestoneCatalog
    {
        private readonly List<MilestoneDef> _all;
        private readonly Dictionary<string, MilestoneDef> _byId;

        public MilestoneCatalog(IEnumerable<MilestoneDef> defs)
        {
            _all = new List<MilestoneDef>(defs);
            _all.Sort((a, b) =>
            {
                int cmp = a.FollowerThreshold.CompareTo(b.FollowerThreshold);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Id, b.Id);
            });

            _byId = new Dictionary<string, MilestoneDef>();
            foreach (MilestoneDef def in _all)
            {
                if (!_byId.TryAdd(def.Id, def))
                {
                    throw new ArgumentException($"Duplicate milestone id: {def.Id}");
                }
            }
        }

        public IReadOnlyList<MilestoneDef> All => _all;

        public bool TryGet(string id, out MilestoneDef def) => _byId.TryGetValue(id, out def);
    }
}
