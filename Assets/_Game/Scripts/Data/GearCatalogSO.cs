using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// The only place the game learns which gear exists. Adding a tier = create a
    /// GearSO + drag it into its GearLineSO. Adding a line = create a GearLineSO + drag
    /// into this list. Zero code either way. See SPEC-money-gear.md §4.1.
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Gear Catalog", fileName = "GearCatalog")]
    public sealed class GearCatalogSO : ScriptableObject
    {
        [SerializeField] private List<GearLineSO> _lines = new List<GearLineSO>();

        public IReadOnlyList<GearLineSO> Lines => _lines;

        public IEnumerable<GearDef> ToCore()
        {
            var defs = new List<GearDef>();
            foreach (GearLineSO line in _lines)
            {
                if (line == null) continue;
                foreach (GearSO gear in line.Tiers)
                {
                    if (gear != null) defs.Add(gear.ToCore());
                }
            }
            return defs;
        }

        public List<string> AllGearIds()
        {
            var ids = new List<string>();
            foreach (GearLineSO line in _lines)
            {
                if (line == null) continue;
                foreach (GearSO gear in line.Tiers)
                {
                    if (gear != null) ids.Add(gear.Id);
                }
            }
            return ids;
        }

        private void OnValidate()
        {
            var seenIds = new HashSet<string>();
            foreach (GearLineSO line in _lines)
            {
                if (line == null) continue;

                var tiersInLine = new List<int>();
                foreach (GearSO gear in line.Tiers)
                {
                    if (gear == null) continue;

                    if (!string.IsNullOrEmpty(gear.Id) && !seenIds.Add(gear.Id))
                    {
                        Debug.LogError($"GearCatalogSO '{name}': duplicate gear id '{gear.Id}' across lines.", this);
                    }
                    tiersInLine.Add(gear.Tier);
                }

                tiersInLine.Sort();
                for (int i = 0; i < tiersInLine.Count; i++)
                {
                    if (tiersInLine[i] != i + 1)
                    {
                        Debug.LogError($"GearCatalogSO '{name}': line '{line.Id}' tiers must be contiguous 1..n (found {string.Join(",", tiersInLine)}).", this);
                        break;
                    }
                }

                // SPEC-content-gear.md §5: monotonic within a line -- every T2 field must
                // be >= its T1 counterpart (tiers REPLACE, so a non-monotonic tier would
                // be a downgrade the player paid for).
                var sortedTiers = new List<GearSO>(line.Tiers);
                sortedTiers.RemoveAll(g => g == null);
                sortedTiers.Sort((a, b) => a.Tier.CompareTo(b.Tier));
                for (int i = 1; i < sortedTiers.Count; i++)
                {
                    GearSO prev = sortedTiers[i - 1];
                    GearSO cur = sortedTiers[i];
                    CheckMonotonic(line.Id, prev, cur, prev.BonusPoints, cur.BonusPoints, "_bonusPoints");
                    CheckMonotonic(line.Id, prev, cur, prev.CapBonusCreativity, cur.CapBonusCreativity, "_capBonusCreativity");
                    CheckMonotonic(line.Id, prev, cur, prev.CapBonusVisuals, cur.CapBonusVisuals, "_capBonusVisuals");
                    CheckMonotonic(line.Id, prev, cur, prev.CapBonusProduction, cur.CapBonusProduction, "_capBonusProduction");
                    CheckMonotonic(line.Id, prev, cur, prev.CapBonusEngagement, cur.CapBonusEngagement, "_capBonusEngagement");
                    CheckMonotonic(line.Id, prev, cur, prev.BaselineCreativity, cur.BaselineCreativity, "_baselineCreativity");
                    CheckMonotonic(line.Id, prev, cur, prev.BaselineVisuals, cur.BaselineVisuals, "_baselineVisuals");
                    CheckMonotonic(line.Id, prev, cur, prev.BaselineProduction, cur.BaselineProduction, "_baselineProduction");
                    CheckMonotonic(line.Id, prev, cur, prev.BaselineEngagement, cur.BaselineEngagement, "_baselineEngagement");
                    CheckMonotonic(line.Id, prev, cur, prev.StageTickReduction, cur.StageTickReduction, "_stageTickReduction");
                }
            }
        }

        private void CheckMonotonic(string lineId, GearSO prev, GearSO cur, float prevValue, float curValue, string fieldName)
        {
            if (curValue < prevValue)
            {
                Debug.LogError($"GearCatalogSO '{name}': line '{lineId}' tier {cur.Tier} field {fieldName} ({curValue}) is below tier {prev.Tier} ({prevValue}) -- tiers replace, so a downgrade is not allowed.", this);
            }
        }
    }
}
