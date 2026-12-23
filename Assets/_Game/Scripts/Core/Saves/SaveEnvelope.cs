namespace Game.Core.Saves
{
    /// <summary>The versioned wrapper written to disk. See SPEC-save-load.md §4.2.</summary>
    public sealed class SaveEnvelope
    {
        public int SchemaVersion;
        public long SavedAtUnixMs;
        public int TicksPerGameDay;
        public GameState State;
    }
}
