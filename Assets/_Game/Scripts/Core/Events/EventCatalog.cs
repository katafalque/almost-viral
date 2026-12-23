using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>SPEC-events.md §4.3: the eligible pool is built in catalog LIST ORDER
    /// (not just membership) and PickByWeight walks it — reordering/inserting into
    /// EventCatalog.asset changes which event a given (seed, trigger, key) picks.
    /// Nothing historical is affected (a resolved event has already mutated state and
    /// is gone). Mirrors TopicCatalogSO's own order-dependency (SPEC-trends.md §1.5).</summary>
    public sealed class EventCatalog
    {
        private readonly List<EventDef> _all;
        private readonly Dictionary<string, EventDef> _byId;

        public EventCatalog(IEnumerable<EventDef> defs)
        {
            _all = new List<EventDef>(defs);
            _byId = new Dictionary<string, EventDef>();
            foreach (EventDef def in _all)
            {
                _byId[def.Id] = def;
            }
        }

        public IReadOnlyList<EventDef> All => _all;

        public bool TryGet(string id, out EventDef def) => _byId.TryGetValue(id, out def);
    }
}
