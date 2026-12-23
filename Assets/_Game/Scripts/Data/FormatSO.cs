using Game.Core.Creation;
using Game.Core.Scoring;
using UnityEngine;

namespace Game.Data
{
    /// <summary>SPEC-content-creation.md §4.1: mirrors TopicSO's shape exactly. Authors
    /// only the 4 allocatable weights (must sum to 1000 - ScoringConfig.FreshnessWeightPermille,
    /// i.e. 750 at the shipped 250) -- Freshness's weight is inserted by FormatWeights.FromAuthored.</summary>
    [CreateAssetMenu(menuName = "Influence/Format", fileName = "Format")]
    public sealed class FormatSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Sprite _icon;
        [SerializeField] private Color _accentColor = Color.white;
        [SerializeField, TextArea] private string _flavorText;

        [SerializeField, Range(100, 300)] private int _weightCreativity = 200;
        [SerializeField, Range(100, 300)] private int _weightVisuals = 200;
        [SerializeField, Range(100, 300)] private int _weightProduction = 200;
        [SerializeField, Range(100, 300)] private int _weightEngagement = 200;

        [SerializeField, Range(-1f, 1f)] private float _biasCreativity;
        [SerializeField, Range(-1f, 1f)] private float _biasVisuals;
        [SerializeField, Range(-1f, 1f)] private float _biasProduction;
        [SerializeField, Range(-1f, 1f)] private float _biasEngagement;

        /// <summary>SPEC-economy-costs.md §2.1: the cash cost of picking this format at
        /// the Concept stage, before any budget tier is chosen. Vlog stays $0 -- the
        /// anti-softlock floor (G2).</summary>
        [SerializeField, Min(0)] private long _baseCostCash;

        public string Id => _id;
        public long BaseCostCash => _baseCostCash;
        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public Color AccentColor => _accentColor;
        public string FlavorText => _flavorText;

        public int WeightCreativity => _weightCreativity;
        public int WeightVisuals => _weightVisuals;
        public int WeightProduction => _weightProduction;
        public int WeightEngagement => _weightEngagement;

        public FormatDef ToCore(ScoringConfig cfg)
        {
            FormatWeights weights = FormatWeights.FromAuthored(_weightCreativity, _weightVisuals, _weightProduction, _weightEngagement, cfg);

            var bias = new double[5];
            bias[(int)ScoreCategory.Creativity] = _biasCreativity;
            bias[(int)ScoreCategory.Visuals] = _biasVisuals;
            bias[(int)ScoreCategory.Production] = _biasProduction;
            bias[(int)ScoreCategory.Engagement] = _biasEngagement;

            return new FormatDef(_id, weights, bias, _baseCostCash);
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogError($"FormatSO '{name}': _id must not be empty.", this);
            }

            int sum = _weightCreativity + _weightVisuals + _weightProduction + _weightEngagement;
            if (sum != 750)
            {
                Debug.LogError($"FormatSO '{name}': the 4 authored weights sum to {sum}, expected 750.", this);
            }
        }
    }
}
