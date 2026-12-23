namespace Game.Core.Mastery
{
    /// <summary>
    /// SPEC-content-mastery.md §4: the hype roll's own disjoint RNG stream, mirroring
    /// Game.Core.Creation.CreationRng's pattern (a fresh, never-before-used odd
    /// multiplier over the same (seed, postIndex) base term, so it can never alias the
    /// post/craft/card streams).
    /// </summary>
    public static class HypeRng
    {
        public static ulong Seed(int gameSeed, int postIndex)
        {
            return (ulong)gameSeed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex + 1) * 0x2545F4914F6CDD1DUL;
        }
    }
}
