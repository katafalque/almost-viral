using System.Collections.Generic;
using Game.Core.Creation;
using Game.Core.Scoring;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Mirrors TopicCatalogSO. Adding format #6 = create the SO + drag it into
    /// this list. Zero code changes.</summary>
    [CreateAssetMenu(menuName = "Influence/Format Catalog", fileName = "FormatCatalog")]
    public sealed class FormatCatalogSO : ScriptableObject
    {
        [SerializeField] private List<FormatSO> _formats = new List<FormatSO>();

        public IReadOnlyList<FormatSO> Formats => _formats;

        public IEnumerable<FormatDef> ToCore(ScoringConfig cfg)
        {
            var defs = new List<FormatDef>();
            foreach (FormatSO f in _formats)
            {
                if (f != null) defs.Add(f.ToCore(cfg));
            }
            return defs;
        }

        private void OnValidate()
        {
            var seenIds = new HashSet<string>();
            bool hasFreeFormat = false;
            foreach (FormatSO f in _formats)
            {
                if (f == null) continue;
                if (!string.IsNullOrEmpty(f.Id) && !seenIds.Add(f.Id))
                {
                    Debug.LogError($"FormatCatalogSO '{name}': duplicate format id '{f.Id}'.", this);
                }
                if (f.BaseCostCash == 0) hasFreeFormat = true;
            }

            // SPEC-economy-costs.md §4 (G2): the anti-softlock floor -- at least one
            // format must cost $0, or CreationCost.CheapestTotal can never be 0.
            if (_formats.Count > 0 && !hasFreeFormat)
            {
                Debug.LogError($"FormatCatalogSO '{name}': no format has _baseCostCash == 0 -- the $0 anti-softlock floor is broken.", this);
            }
        }
    }
}
