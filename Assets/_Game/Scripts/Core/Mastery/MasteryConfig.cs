namespace Game.Core.Mastery
{
    /// <summary>
    /// SPEC-content-mastery.md §3/§4/§5. Frozen fixture via Default() (project policy
    /// F3) -- this generation of specs ships no MasteryConfig.asset override beyond
    /// mirroring these defaults.
    /// </summary>
    public sealed class MasteryConfig
    {
        public int XpBase = 10;
        public int XpPerScorePoint = 1;

        /// <summary>Length 4, [0]==0, strictly increasing.</summary>
        public int[] TierThresholds = { 0, 120, 360, 800 };

        public string[] TierNames = { "Newbie", "Familiar", "Skilled", "Expert" };
        public int MinSpecializationTier = 1;

        public int HypeMinScoreSum = 14;
        public int HypeBasePermille = 15;
        public int HypeScorePermillePerPoint = 9;
        public int HypeTrendPermille = 55;
        public int[] HypeMasteryPermilleByTier = { 0, 25, 60, 110 };
        public int HypeMaxPermille = 400;
        public double HypeReachMultiplier = 2.2;

        public int OffSpecChurnPermille = 4;
        public int OffSpecChurnMaxPerPost = 40;
        public int[] OffSpecChurnTierSoftenPermille = { 1000, 750, 400, 0 };
        public int OffSpecChurnMinTier = 3;

        public int PivotGraceDays = 7;
        public int PivotCooldownDays = 21;
        public int PivotGraceChurnPermille = 250;

        public static MasteryConfig Default()
        {
            return new MasteryConfig
            {
                XpBase = 10,
                XpPerScorePoint = 1,
                TierThresholds = new[] { 0, 120, 360, 800 },
                TierNames = new[] { "Newbie", "Familiar", "Skilled", "Expert" },
                MinSpecializationTier = 1,
                HypeMinScoreSum = 14,
                HypeBasePermille = 15,
                HypeScorePermillePerPoint = 9,
                HypeTrendPermille = 55,
                HypeMasteryPermilleByTier = new[] { 0, 25, 60, 110 },
                HypeMaxPermille = 400,
                HypeReachMultiplier = 2.2,
                OffSpecChurnPermille = 4,
                OffSpecChurnMaxPerPost = 40,
                OffSpecChurnTierSoftenPermille = new[] { 1000, 750, 400, 0 },
                OffSpecChurnMinTier = 3,
                PivotGraceDays = 7,
                PivotCooldownDays = 21,
                PivotGraceChurnPermille = 250,
            };
        }
    }
}
