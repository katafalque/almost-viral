namespace Game.Core
{
    /// <summary>SPEC-events.md §3.1: the effect vocabulary. SPEC-economy-time.md §10:
    /// EnergyDelta is dropped (default = DROP, the conservative option — the
    /// design-coherent cash conversion is blocked by EVENT-PACK-v1.md's own human "NO
    /// cash effects" ruling, escalated as F-C2). default(EventEffects) is fully
    /// neutral by construction (the zero-trap invariant: every field's neutral value
    /// is 0, including the reach modifier, which is authored as a percent bonus rather
    /// than a multiplier).</summary>
    public readonly struct EventEffects
    {
        public readonly int FollowersDelta;
        public readonly int NextPostReachBonusPercent;

        public EventEffects(int followersDelta, int nextPostReachBonusPercent)
        {
            FollowersDelta = followersDelta;
            NextPostReachBonusPercent = nextPostReachBonusPercent;
        }

        public double NextPostReachMultiplier => 1.0 + NextPostReachBonusPercent / 100.0;

        public bool IsNeutral => FollowersDelta == 0 && NextPostReachBonusPercent == 0;
    }
}
