namespace Game.Core.Creation
{
    /// <summary>SPEC-economy-costs.md §5.2: a 5th disjoint RNG stream over the shared
    /// base term, using an odd multiplier used nowhere else in the codebase.</summary>
    public static class BudgetRng
    {
        public static ulong Seed(int gameSeed, int postIndex)
        {
            return (ulong)gameSeed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex + 1) * 0x8EBC6AF09C88C6E3UL;
        }
    }
}
