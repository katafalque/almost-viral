namespace Game.Core.Creation
{
    /// <summary>SPEC-content-creation.md §3/§6. Ready == all three stages committed;
    /// ToPlan()/publish are only meaningful there.</summary>
    public enum CreationStage
    {
        Concept = 0,
        Production = 1,
        Polish = 2,
        Ready = 3,
    }
}
