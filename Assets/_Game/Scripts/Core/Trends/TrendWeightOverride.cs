namespace Game.Core
{
    /// <summary>Per-topic weight override for trend selection. See SPEC-trends.md §1.3/§6.1.</summary>
    public readonly struct TrendWeightOverride
    {
        public readonly string TopicId;
        public readonly double Weight;

        public TrendWeightOverride(string topicId, double weight)
        {
            TopicId = topicId;
            Weight = weight;
        }
    }
}
