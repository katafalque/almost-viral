using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>The only place the game learns which milestones exist. Adding a
    /// milestone = create the SO + drag it into this list. Zero code changes
    /// (SPEC-milestones.md §3.3, test 25). OnValidate is authoring hygiene only —
    /// the Core catalog sorts defensively (MilestoneCatalog ctor), so file order can
    /// never break the game.</summary>
    [CreateAssetMenu(menuName = "Influence/Milestone Catalog", fileName = "MilestoneCatalog")]
    public sealed class MilestoneCatalogSO : ScriptableObject
    {
        [SerializeField] private List<MilestoneSO> _milestones = new List<MilestoneSO>();

        public IReadOnlyList<MilestoneSO> Milestones => _milestones;

        public IEnumerable<MilestoneDef> ToCore()
        {
            var defs = new List<MilestoneDef>();
            foreach (MilestoneSO m in _milestones)
            {
                if (m != null) defs.Add(m.ToCore());
            }
            return defs;
        }

        public List<string> AllMilestoneIds()
        {
            var ids = new List<string>();
            foreach (MilestoneSO m in _milestones)
            {
                if (m != null) ids.Add(m.Id);
            }
            return ids;
        }

        private void OnValidate()
        {
            var seenIds = new HashSet<string>();
            int lastThreshold = int.MinValue;
            foreach (MilestoneSO m in _milestones)
            {
                if (m == null) continue;

                if (!string.IsNullOrEmpty(m.Id) && !seenIds.Add(m.Id))
                {
                    Debug.LogError($"MilestoneCatalogSO '{name}': duplicate milestone id '{m.Id}'.", this);
                }

                if (m.FollowerThreshold <= lastThreshold)
                {
                    Debug.LogError($"MilestoneCatalogSO '{name}': thresholds must be strictly ascending in list order (authoring hygiene only).", this);
                }
                lastThreshold = m.FollowerThreshold;
            }
        }
    }
}
