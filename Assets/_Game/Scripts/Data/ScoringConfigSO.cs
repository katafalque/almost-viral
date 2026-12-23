using Game.Core.Scoring;
using UnityEngine;

namespace Game.Data
{
    /// <summary>SPEC-content-scores.md §4. Mirrors ScoringConfig. FreshnessWeightPermille
    /// is a LOCKED constant, not designer data (§3.1) -- it is serialized here so it has
    /// one shipped value, but no format asset may author it independently.</summary>
    [CreateAssetMenu(menuName = "Influence/Scoring Config", fileName = "ScoringConfig")]
    public sealed class ScoringConfigSO : ScriptableObject
    {
        [SerializeField] private int _freshnessWeightPermille = 250;
        [SerializeField] private int _weightScale = 1000;
        [SerializeField] private int _minScoreSum = 3;
        [SerializeField] private int _maxScoreSum = 30;
        [SerializeField] private int _minCategoryWeightPermille = 100;
        [SerializeField] private int _maxCategoryWeightPermille = 300;

        public int FreshnessWeightPermille => _freshnessWeightPermille;
        public int WeightScale => _weightScale;
        public int MinScoreSum => _minScoreSum;
        public int MaxScoreSum => _maxScoreSum;
        public int MinCategoryWeightPermille => _minCategoryWeightPermille;
        public int MaxCategoryWeightPermille => _maxCategoryWeightPermille;

        public ScoringConfig ToCore()
        {
            return new ScoringConfig
            {
                FreshnessWeightPermille = _freshnessWeightPermille,
                WeightScale = _weightScale,
                MinScoreSum = _minScoreSum,
                MaxScoreSum = _maxScoreSum,
                MinCategoryWeightPermille = _minCategoryWeightPermille,
                MaxCategoryWeightPermille = _maxCategoryWeightPermille,
            };
        }
    }
}
