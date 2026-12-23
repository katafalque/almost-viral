using Game.Core.Creation;
using UnityEngine;

namespace Game.Data
{
    /// <summary>SPEC-economy-costs.md §2.2: mirrors GearSO's shape. Index 0 MUST be the
    /// free floor (Cost == 0) -- enforced both here (OnValidate) and structurally by
    /// BudgetTierCatalog's constructor (G1).</summary>
    [CreateAssetMenu(menuName = "Influence/Budget Tier", fileName = "BudgetTier")]
    public sealed class BudgetTierSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, Min(0)] private int _index;
        [SerializeField, Min(0)] private long _cost;
        [SerializeField, Min(0)] private int _bonusPoints;
        [SerializeField, Min(0f)] private float _visualsBaselineBonus;
        [SerializeField, Min(0f)] private float _productionBaselineBonus;

        [Tooltip("Must sum to 1000.")]
        [SerializeField] private int[] _outcomePermille = { 1000 };

        [Tooltip("Same length as _outcomePermille. Applied as (1 + pct/100) into the reach (B) multiplicand.")]
        [SerializeField] private int[] _outcomeReachPercent = { 0 };

        [Tooltip("Phase-3 flavor lookup slots, same length as the outcome arrays. Never read by Core.")]
        [SerializeField] private string[] _outcomeIds = { "" };

        public string Id => _id;
        public string DisplayName => _displayName;
        public int Index => _index;
        public long Cost => _cost;
        public int BonusPoints => _bonusPoints;
        public float VisualsBaselineBonus => _visualsBaselineBonus;
        public float ProductionBaselineBonus => _productionBaselineBonus;
        public int[] OutcomePermille => _outcomePermille;
        public int[] OutcomeReachPercent => _outcomeReachPercent;

        public BudgetTierDef ToCore()
        {
            return new BudgetTierDef(_id, _index, _cost, _bonusPoints,
                _visualsBaselineBonus, _productionBaselineBonus,
                (int[])_outcomePermille.Clone(), (int[])_outcomeReachPercent.Clone(), (string[])_outcomeIds.Clone());
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogError($"BudgetTierSO '{name}': _id must not be empty.", this);
            }
            if (_index == 0 && _cost != 0)
            {
                Debug.LogError($"BudgetTierSO '{name}': index-0 tier must be the free floor (Cost == 0), G1.", this);
            }
            if (_outcomePermille == null || _outcomeReachPercent == null || _outcomePermille.Length != _outcomeReachPercent.Length || _outcomePermille.Length == 0)
            {
                Debug.LogError($"BudgetTierSO '{name}': _outcomePermille and _outcomeReachPercent must be non-empty and the same length.", this);
                return;
            }

            int sum = 0;
            foreach (int p in _outcomePermille) sum += p;
            if (sum != 1000)
            {
                Debug.LogError($"BudgetTierSO '{name}': _outcomePermille sums to {sum}, expected 1000.", this);
            }
        }
    }
}
