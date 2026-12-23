namespace Game.Core.Economy
{
    /// <summary>Save-ready POCO, mirrors Mastery.TopicMastery (GameState forbids
    /// Dictionary). SPEC-economy-income.md §5 / SPEC-economy-migration.md §2.2. Fields
    /// are inert this dispatch — HustleService (Spec B) is not yet built; only the save
    /// shape is landed here so the v6 codec has somewhere to bind "hustles".</summary>
    public sealed class HustleRecord
    {
        public string Id;
        public int Uses;
        public int FlavorIndex;
    }
}
