namespace Game.Core
{
    /// <summary>Pure mirror of GearSO. See SPEC-money-gear.md §4.1 (legacy triangular-draw
    /// fields) and SPEC-content-gear.md §5 (appended-optional plan-path payload).</summary>
    public readonly struct GearDef
    {
        public readonly string Id;
        public readonly string LineId;
        public readonly int Tier;
        public readonly long Cost;
        public readonly ScoreAxis Axis;
        public readonly double BaselineBonus;

        /// <summary>Always &lt;= 0 — gear only ever tightens variance.</summary>
        public readonly double VarianceDelta;

        /// <summary>SPEC-content-gear.md §2/§5: added to CreationConfig.BasePoints.</summary>
        public readonly int BonusPoints;

        /// <summary>Length 5, indexed by ScoreCategory. Index[Freshness] is ALWAYS 0.</summary>
        public readonly int[] CategoryCapBonus;

        /// <summary>Length 5, indexed by ScoreCategory. Index[Freshness] is ALWAYS 0.</summary>
        public readonly double[] CategoryBaselineBonus;

        /// <summary>0..CreationConfig.MaxStageTickReduction (2). The PC editing-speed
        /// mechanic (§7).</summary>
        public readonly int StageTickReduction;

        /// <summary>Appended-optional ctor params (SPEC-content-gear.md §5, the TopicDef
        /// precedent) so every existing `new GearDef(...)` call site and test compiles
        /// unchanged. Null arrays default to a zeroed length-5 array.</summary>
        public GearDef(string id, string lineId, int tier, long cost, ScoreAxis axis, double baselineBonus, double varianceDelta,
            int bonusPoints = 0, int[] categoryCapBonus = null, double[] categoryBaselineBonus = null, int stageTickReduction = 0)
        {
            Id = id;
            LineId = lineId;
            Tier = tier;
            Cost = cost;
            Axis = axis;
            BaselineBonus = baselineBonus;
            VarianceDelta = varianceDelta;
            BonusPoints = bonusPoints;
            CategoryCapBonus = categoryCapBonus ?? new int[5];
            CategoryBaselineBonus = categoryBaselineBonus ?? new double[5];
            StageTickReduction = stageTickReduction;
        }
    }
}
