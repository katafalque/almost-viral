using System.Collections.Generic;
using Game.Core.Economy;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Mirrors GearCatalogSO/FormatCatalogSO. Adding a 4th hustle = create the
    /// SO + drag it into this list.</summary>
    [CreateAssetMenu(menuName = "Influence/Hustle Catalog", fileName = "HustleCatalog")]
    public sealed class HustleCatalogSO : ScriptableObject
    {
        [SerializeField] private List<HustleSO> _hustles = new List<HustleSO>();

        public IReadOnlyList<HustleSO> Hustles => _hustles;

        public IEnumerable<HustleDef> ToCore()
        {
            var defs = new List<HustleDef>();
            foreach (HustleSO h in _hustles)
            {
                if (h != null) defs.Add(h.ToCore());
            }
            return defs;
        }

        public List<string> AllHustleIds()
        {
            var ids = new List<string>();
            foreach (HustleSO h in _hustles)
            {
                if (h != null) ids.Add(h.Id);
            }
            return ids;
        }

        private void OnValidate()
        {
            var seenIds = new HashSet<string>();
            foreach (HustleSO h in _hustles)
            {
                if (h == null) continue;
                if (!string.IsNullOrEmpty(h.Id) && !seenIds.Add(h.Id))
                {
                    Debug.LogError($"HustleCatalogSO '{name}': duplicate hustle id '{h.Id}'.", this);
                }
            }
        }
    }
}
