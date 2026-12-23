using System;

namespace Game.Data
{
    /// <summary>Inspector-editable per-topic weight override for TrendConfigSO. See SPEC-trends.md §6.1.</summary>
    [Serializable]
    public sealed class TrendWeightEntry
    {
        [UnityEngine.SerializeField] private string _topicId;
        [UnityEngine.SerializeField] private float _weight = 1f;

        public string TopicId => _topicId;
        public float Weight => _weight;
    }
}
