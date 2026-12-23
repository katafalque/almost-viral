namespace Game.Core.Scoring
{
    /// <summary>
    /// SPEC-content-scores.md §2. Order is PINNED — it is the pip-row order, the save
    /// key order, and the index into every length-5 array in Specs C-F. Never reorder.
    /// </summary>
    public enum ScoreCategory
    {
        Creativity = 0,
        Freshness = 1,
        Visuals = 2,
        Production = 3,
        Engagement = 4,
    }
}
