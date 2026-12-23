namespace Game.Core
{
    /// <summary>
    /// Pure mirror of BalanceConfigSO. Game.Core never sees a ScriptableObject;
    /// Game.Data maps its SO into this via ToCore().
    /// </summary>
    public sealed class BalanceConfig
    {
        public int PostLifetimeDays;
        public double FollowerReachRate;
        public double DiscoveryFlat;
        public double DiscoveryCoefficient;
        public double QualityFloor;
        public double QualityGain;
        public double RngMin;
        public double RngSpan;
        public int[] CurveWeightsPerMille;
        public int[] FreshnessPenaltiesByLag;
        public int TopicHistoryLength;
        public double ConversionBaseRate;
        public double ConversionSoftCap;
        public double ConversionQualityFloor;
        public double ConversionQualityGain;
        public double RealSecondsPerGameDay;
        public int TicksPerGameDay;

        /// <summary>
        /// Floor gear-adjusted score variance can never drop below (SPEC-money-gear.md
        /// §2.1/§4.4). Spec-tabulated as an EconomyConfig field, but the actual consumer
        /// (ScoreGenerator.Generate) only ever receives BalanceConfig — mirrored here too
        /// so the formula compiles against the config object it's actually given. Same
        /// locked value (0.5) in both places; see the phase report for this deviation.
        /// </summary>
        public double MinScoreVariance;

        public static BalanceConfig Default()
        {
            return new BalanceConfig
            {
                PostLifetimeDays = 14,
                FollowerReachRate = 0.40,
                DiscoveryFlat = 40.0,
                DiscoveryCoefficient = 22.0,
                QualityFloor = 0.20,
                QualityGain = 0.002,
                RngMin = 0.85,
                RngSpan = 0.30,
                CurveWeightsPerMille = new[] { 210, 270, 165, 110, 75, 52, 36, 26, 18, 13, 9, 7, 5, 4 },
                FreshnessPenaltiesByLag = new[] { 4, 3, 2, 1 },
                TopicHistoryLength = 8,
                ConversionBaseRate = 0.10,
                ConversionSoftCap = 5000.0,
                ConversionQualityFloor = 0.60,
                ConversionQualityGain = 0.40,
                RealSecondsPerGameDay = 5.0,
                TicksPerGameDay = 8,
                MinScoreVariance = 0.5,
            };
        }
    }
}
