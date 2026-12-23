using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>The only place the game learns which events exist. Adding an event =
    /// create the SO + drag it into this list. Zero code changes (SPEC-events.md §2.1,
    /// test 31). List ORDER affects which event a seed picks (§4.3) — reordering the
    /// pack is a design change, not a refactor.</summary>
    [CreateAssetMenu(menuName = "Influence/Event Catalog", fileName = "EventCatalog")]
    public sealed class EventCatalogSO : ScriptableObject
    {
        [SerializeField] private List<EventSO> _events = new List<EventSO>();

        public IReadOnlyList<EventSO> Events => _events;

        public IEnumerable<EventDef> ToCore()
        {
            var defs = new List<EventDef>();
            foreach (EventSO e in _events)
            {
                if (e != null) defs.Add(e.ToCore());
            }
            return defs;
        }

        public List<string> AllEventIds()
        {
            var ids = new List<string>();
            foreach (EventSO e in _events)
            {
                if (e != null) ids.Add(e.Id);
            }
            return ids;
        }

        private void OnValidate()
        {
            var seenIds = new HashSet<string>();
            foreach (EventSO e in _events)
            {
                if (e == null) continue;
                if (!string.IsNullOrEmpty(e.Id) && !seenIds.Add(e.Id))
                {
                    Debug.LogError($"EventCatalogSO '{name}': duplicate event id '{e.Id}'.", this);
                }
            }
        }
    }
}
