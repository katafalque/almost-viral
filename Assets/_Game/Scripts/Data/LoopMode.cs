namespace Game.Data
{
    /// <summary>
    /// Frame-swap playback mode, shared by <see cref="CharacterAnimSO"/> (authoring) and
    /// <c>Game.Presentation.Character.Flipbook</c> (playback).
    /// DEVIATION from SPEC-pixel-pivot-phase4 §4.1, which declares this enum inside
    /// Game.Presentation.Character: CharacterAnimSO (§4.3) lives in Game.Data and Game.Data
    /// cannot reference Game.Presentation (Game.Presentation.asmdef already references
    /// Game.Data, so the reverse would be a circular assembly reference, not just a style
    /// violation). Minimal fix: LoopMode is defined once, here, in the lower layer both sides
    /// can see; Flipbook references Game.Data.LoopMode instead of declaring its own. Logged per
    /// orchestrator instructions as a spec conflict + minimal fix, not an improvised redesign.
    /// </summary>
    public enum LoopMode
    {
        Loop,
        PingPong,
        OneShot,
    }
}
