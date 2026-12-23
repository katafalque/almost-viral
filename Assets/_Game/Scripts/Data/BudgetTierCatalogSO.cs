using System.Collections.Generic;
using Game.Core.Creation;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Mirrors GearCatalogSO/FormatCatalogSO. Adding a 4th tier = create the SO
    /// + drag it into this list (Spec A §13 explicitly leaves a 4th tier out of scope,
    /// but the catalog shape is zero-code either way).</summary>
    [CreateAssetMenu(menuName = "Influence/Budget Tier Catalog", fileName = "BudgetTierCatalog")]
    public sealed class BudgetTierCatalogSO : ScriptableObject
    {
        [SerializeField] private List<BudgetTierSO> _tiers = new List<BudgetTierSO>();

        public IReadOnlyList<BudgetTierSO> Tiers => _tiers;

        public IEnumerable<BudgetTierDef> ToCore()
        {
            var defs = new List<BudgetTierDef>();
            foreach (BudgetTierSO t in _tiers)
            {
                if (t != null) defs.Add(t.ToCore());
            }
            return defs;
        }

        private void OnValidate()
        {
            var seenIds = new HashSet<string>();
            var seenIndices = new HashSet<int>();
            foreach (BudgetTierSO t in _tiers)
            {
                if (t == null) continue;
                if (!string.IsNullOrEmpty(t.Id) && !seenIds.Add(t.Id))
                {
                    Debug.LogError($"BudgetTierCatalogSO '{name}': duplicate tier id '{t.Id}'.", this);
                }
                if (!seenIndices.Add(t.Index))
                {
                    Debug.LogError($"BudgetTierCatalogSO '{name}': duplicate tier index {t.Index}.", this);
                }
            }
        }
    }
}
