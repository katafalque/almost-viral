namespace Game.Core
{
    /// <summary>SPEC-content-pacing.md §6. Not directly worked-example-tested — any
    /// reasonable, monotonic split of the "day" span between Wake and NightStart is
    /// conforming; the presentation glyph consuming this is Phase 4 scope.</summary>
    public enum DayPhase
    {
        Night,
        Morning,
        Midday,
        Evening,
    }
}
