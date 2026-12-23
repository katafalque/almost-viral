namespace Game.Core.Creation
{
    /// <summary>SPEC-content-creation.md §4.3. Spec E (a later dispatch) fills this with
    /// MasteryService; null passed to CreationSession means every topic resolves tier 0.</summary>
    public interface IMasteryProvider
    {
        int TierFor(string topicId);
    }
}
