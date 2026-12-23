namespace Game.Core
{
    /// <summary>SPEC-economy-time.md §4: sleep survives as pure flavor, no mechanics. A
    /// bed tap resolves to one of two outcomes purely from whether it is game-night —
    /// no energy, no cost, no gate on <c>[+]</c>.</summary>
    public enum BedTapOutcome
    {
        AmbientSleep,
        Denied,
    }

    /// <summary>Pure static rule, testable with no Unity reference. Night -&gt;
    /// AmbientSleep (the character walks over and sleeps, pure ambience — no screen
    /// change, no clock-speed change, no ticks, no summary, no state mutation); else
    /// Denied (the bed-denied shake).</summary>
    public static class BedInteraction
    {
        public static BedTapOutcome Resolve(bool isNight) => isNight ? BedTapOutcome.AmbientSleep : BedTapOutcome.Denied;
    }
}
