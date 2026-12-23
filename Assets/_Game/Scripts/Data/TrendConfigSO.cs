using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Influence/Trend Config", fileName = "TrendConfig")]
    public sealed class TrendConfigSO : ScriptableObject
    {
        [SerializeField, Min(1)]
        private int _rotationPeriodDays = 7;

        [Tooltip("Below ~1.38 the mechanic collapses to 'ride once'; above ~1.80 Freshness stops mattering. See SPEC-trends §2.2.")]
        [SerializeField, Range(1f, 3f)]
        private float _onTrendReachMultiplier = 1.45f;

        [SerializeField, Min(0.0001f)]
        private float _defaultTopicWeight = 1f;

        [SerializeField]
        private List<TrendWeightEntry> _weights = new List<TrendWeightEntry>();

        public int RotationPeriodDays => _rotationPeriodDays;
        public float OnTrendReachMultiplier => _onTrendReachMultiplier;
        public float DefaultTopicWeight => _defaultTopicWeight;
        public IReadOnlyList<TrendWeightEntry> Weights => _weights;

        public TrendConfig ToCore()
        {
            var overrides = new TrendWeightOverride[_weights.Count];
            for (int i = 0; i < _weights.Count; i++)
            {
                overrides[i] = new TrendWeightOverride(_weights[i].TopicId, _weights[i].Weight);
            }

            return new TrendConfig
            {
                RotationPeriodDays = _rotationPeriodDays,
                OnTrendReachMultiplier = _onTrendReachMultiplier,
                DefaultTopicWeight = _defaultTopicWeight,
                Weights = overrides,
            };
        }

        private void OnValidate()
        {
            if (_rotationPeriodDays < 1)
            {
                Debug.LogError($"TrendConfigSO '{name}': _rotationPeriodDays must be >= 1.", this);
            }

            if (_onTrendReachMultiplier < 1f)
            {
                Debug.LogError($"TrendConfigSO '{name}': _onTrendReachMultiplier must be >= 1.", this);
            }

            var seenIds = new HashSet<string>();
            foreach (TrendWeightEntry entry in _weights)
            {
                if (entry == null) continue;

                if (string.IsNullOrEmpty(entry.TopicId))
                {
                    Debug.LogError($"TrendConfigSO '{name}': a weight override has an empty topic id.", this);
                    continue;
                }

                if (!seenIds.Add(entry.TopicId))
                {
                    Debug.LogError($"TrendConfigSO '{name}': duplicate weight override for topic id '{entry.TopicId}'.", this);
                }

                if (entry.Weight <= 0f)
                {
                    Debug.LogError($"TrendConfigSO '{name}': weight for topic id '{entry.TopicId}' must be > 0.", this);
                }
            }
        }
    }
}
