using System.Collections.Generic;
using Game.Core.Creation;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Mirrors EventCatalogSO. Adding card #6 = create the SO + drag it into
    /// this list. Zero code changes.</summary>
    [CreateAssetMenu(menuName = "Influence/Opportunity Card Catalog", fileName = "OpportunityCardCatalog")]
    public sealed class OpportunityCardCatalogSO : ScriptableObject
    {
        [SerializeField] private List<OpportunityCardSO> _cards = new List<OpportunityCardSO>();

        public IReadOnlyList<OpportunityCardSO> Cards => _cards;

        public IEnumerable<OpportunityCardDef> ToCore()
        {
            var defs = new List<OpportunityCardDef>();
            foreach (OpportunityCardSO c in _cards)
            {
                if (c != null) defs.Add(c.ToCore());
            }
            return defs;
        }

        public List<string> AllCardIds()
        {
            var ids = new List<string>();
            foreach (OpportunityCardSO c in _cards)
            {
                if (c != null) ids.Add(c.Id);
            }
            return ids;
        }

        private void OnValidate()
        {
            var seenIds = new HashSet<string>();
            foreach (OpportunityCardSO c in _cards)
            {
                if (c == null) continue;
                if (!string.IsNullOrEmpty(c.Id) && !seenIds.Add(c.Id))
                {
                    Debug.LogError($"OpportunityCardCatalogSO '{name}': duplicate card id '{c.Id}'.", this);
                }
            }
        }
    }
}
