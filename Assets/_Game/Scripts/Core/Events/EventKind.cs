namespace Game.Core
{
    /// <summary>SPEC-events.md §2.1: COSMETIC ONLY — drives avatar tint/kind label/juice.
    /// Never branches logic; the mechanic is EventDef.Choices.Count.</summary>
    public enum EventKind
    {
        Comment = 0,
        Collab = 1,
        Viral = 2,
        Hater = 3,
    }
}
