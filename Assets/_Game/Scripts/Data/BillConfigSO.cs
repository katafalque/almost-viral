using System.Collections.Generic;
using Game.Core;
using Game.Core.Economy;
using UnityEngine;

namespace Game.Data
{
    /// <summary>SPEC-economy-income.md §3.1. Frozen-fixture-vs-asset split (project
    /// policy F3): BillConfig.Default() lives in Core, this asset carries the shipped
    /// balance.</summary>
    [CreateAssetMenu(menuName = "Influence/Bill Config", fileName = "BillConfig")]
    public sealed class BillConfigSO : ScriptableObject
    {
        [SerializeField, Min(1)] private int _daysPerBillCycle = 7;
        [SerializeField, Min(0)] private int _firstBillDay = 7;
        [SerializeField, Min(1)] private int _consequenceDays = 7;
        [SerializeField, Range(0, 1000)] private int _consequencePermille = 900;
        [SerializeField, Min(1000)] private int _coverageMarginPermille = 1250;
        [SerializeField, Min(0)] private int _warningDays = 2;
        [SerializeField] private List<BillTierEntry> _tiers = new List<BillTierEntry>();

        [Tooltip("Referenced ONLY for the §4 coverage-guardrail OnValidate check -- not read by ToCore(). Left unassigned, the check is silently skipped (e.g. an SO created via CreateInstance in a test).")]
        [SerializeField] private HustleCatalogSO _hustleCatalogForCoverageCheck;
        [SerializeField] private DayCycleConfigSO _dayCycleForCoverageCheck;

        public int DaysPerBillCycle => _daysPerBillCycle;
        public int FirstBillDay => _firstBillDay;
        public int ConsequenceDays => _consequenceDays;
        public int ConsequencePermille => _consequencePermille;
        public int CoverageMarginPermille => _coverageMarginPermille;
        public int WarningDays => _warningDays;
        public IReadOnlyList<BillTierEntry> Tiers => _tiers;

        public BillConfig ToCore()
        {
            var tiers = new BillTier[_tiers.Count];
            for (int i = 0; i < _tiers.Count; i++)
            {
                tiers[i] = new BillTier(_tiers[i].MinFollowers, _tiers[i].Amount, _tiers[i].Id);
            }

            return new BillConfig
            {
                DaysPerBillCycle = _daysPerBillCycle,
                FirstBillDay = _firstBillDay,
                ConsequenceDays = _consequenceDays,
                ConsequencePermille = _consequencePermille,
                CoverageMarginPermille = _coverageMarginPermille,
                WarningDays = _warningDays,
                Tiers = tiers,
            };
        }

        private void OnValidate()
        {
            var seenIds = new HashSet<string>();
            var seenFollowers = new HashSet<int>();
            foreach (BillTierEntry t in _tiers)
            {
                if (t == null) continue;
                if (string.IsNullOrEmpty(t.Id))
                {
                    Debug.LogError($"BillConfigSO '{name}': a tier has an empty id.", this);
                }
                else if (!seenIds.Add(t.Id))
                {
                    Debug.LogError($"BillConfigSO '{name}': duplicate tier id '{t.Id}'.", this);
                }
                if (!seenFollowers.Add(t.MinFollowers))
                {
                    Debug.LogError($"BillConfigSO '{name}': duplicate tier MinFollowers {t.MinFollowers}.", this);
                }
            }

            // SPEC-economy-income.md §4: the guardrail. Skipped silently if the
            // cross-referenced assets aren't wired (e.g. CreateInstance in a test).
            if (_hustleCatalogForCoverageCheck != null && _dayCycleForCoverageCheck != null)
            {
                var hustleCatalog = new HustleCatalog(_hustleCatalogForCoverageCheck.ToCore());
                Game.Core.DayCycleConfig dayCycle = _dayCycleForCoverageCheck.ToCore();
                BillConfig core = ToCore();
                if (!BillCoverage.IsCovered(core, hustleCatalog, dayCycle))
                {
                    Debug.LogError($"BillConfigSO '{name}': the largest bill tier exceeds what unlimited hustles alone can cover (§4 guardrail).", this);
                }
            }
        }
    }
}
