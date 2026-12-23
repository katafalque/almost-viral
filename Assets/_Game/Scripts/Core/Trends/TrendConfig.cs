namespace Game.Core
{
    /// <summary>Pure mirror of TrendConfigSO. See SPEC-trends.md §6.1.</summary>
    public sealed class TrendConfig
    {
        public int RotationPeriodDays;
        public double OnTrendReachMultiplier;
        public double DefaultTopicWeight;
        public TrendWeightOverride[] Weights;

        public static TrendConfig Default()
        {
            return new TrendConfig
            {
                RotationPeriodDays = 7,
                OnTrendReachMultiplier = 1.45,
                DefaultTopicWeight = 1.0,
                Weights = System.Array.Empty<TrendWeightOverride>(),
            };
        }
    }
}
