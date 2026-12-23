namespace Game.Presentation.Character
{
    /// <summary>
    /// Ambient (non-Core) presentation poses for the creator character (SPEC-pixel-pivot-phase4
    /// §3.1). Sitting is reachable only via <see cref="AmbientStateMachine.ForceState"/>.
    /// </summary>
    public enum AmbientState
    {
        Idle,
        Walk,
        Selfie,
        Thinking,
        Sleeping,
        Sitting,

        /// <summary>SPEC-milestones.md §7.3: reachable only via ForceState, mirroring
        /// Sitting exactly (F0.9) — zero AmbientStateMachine changes beyond this enum
        /// value and IsStandingState's inclusion of it.</summary>
        Celebrate,
    }
}
