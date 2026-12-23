namespace Game.Core
{
    /// <summary>
    /// Pure mirror of EconomyConfigSO. Money is integer-only end to end; rates are
    /// expressed in micro-dollars per like (1e-6 of a cash unit). See
    /// SPEC-money-gear.md §2.1.
    /// </summary>
    public sealed class EconomyConfig
    {
        public long StartingCash;
        public int RateMicrosBase;
        public int RateMicrosBonus;
        public int RateHalfFollowers;
        public double MinScoreVariance;

        public static EconomyConfig Default()
        {
            return new EconomyConfig
            {
                StartingCash = 60,
                RateMicrosBase = 60_000,
                RateMicrosBonus = 90_000,
                RateHalfFollowers = 4_000,
                MinScoreVariance = 0.5,
            };
        }
    }
}
