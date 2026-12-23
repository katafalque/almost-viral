namespace Game.Core
{
    /// <summary>
    /// Pure mirror of DayCycleConfigSO (SPEC-content-pacing.md §6). Frozen fixture via
    /// Default() — the shipped balance (32.0/50/7 retune) lives in the .asset only.
    /// </summary>
    public sealed class DayCycleConfig
    {
        public int WakeTickOfDay = 2;
        public int NightStartTickOfDay = 7;
        public int[] CreationStageTicks = { 1, 1, 1 };
        public int BurnoutWindowTicks = 8;
        public int[] BurnoutScorePermille = { 1000, 650, 400 };

        /// <summary>SPEC-content-scores.md §4.1: raised 3 -&gt; 5 now that allocation-driven
        /// scores mean the player can no longer blame the dice; the burnout floor is a
        /// mercy, not a humiliation. Unlike most balance numbers this is NOT split
        /// fixture-vs-asset (project policy F3) -- both Default() and the shipped asset
        /// are 5.</summary>
        public int MinEffectiveScoreSum = 5;

        public static DayCycleConfig Default()
        {
            return new DayCycleConfig
            {
                WakeTickOfDay = 2,
                NightStartTickOfDay = 7,
                CreationStageTicks = new[] { 1, 1, 1 },
                BurnoutWindowTicks = 8,
                BurnoutScorePermille = new[] { 1000, 650, 400 },
                MinEffectiveScoreSum = 5,
            };
        }
    }
}
