namespace Game.Core.Economy
{
    /// <summary>SPEC-economy-income.md §2.4 (F-B1). Frozen fixture via Default() --
    /// this generation ships no HustleConfig.asset override (no SO wraps this type).</summary>
    public sealed class HustleConfig
    {
        /// <summary>"You can only work so much in a day" -- 4 ticks == 12 in-game hours.
        /// Enforced against the day the hustle STARTS (clock.CurrentDay).</summary>
        public int MaxTicksPerDay = 4;

        public static HustleConfig Default()
        {
            return new HustleConfig { MaxTicksPerDay = 4 };
        }
    }
}
