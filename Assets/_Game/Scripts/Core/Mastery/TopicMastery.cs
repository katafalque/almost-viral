namespace Game.Core.Mastery
{
    /// <summary>Save-ready POCO, mirrors ContentPiece (GameState forbids Dictionary --
    /// SPEC-content-mastery.md §7).</summary>
    public sealed class TopicMastery
    {
        public string TopicId;
        public int Xp;
    }
}
