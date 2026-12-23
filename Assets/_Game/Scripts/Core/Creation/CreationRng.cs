namespace Game.Core.Creation
{
    /// <summary>
    /// SPEC-content-creation.md §5.2: three disjoint RNG streams over the same
    /// (seed, postIndex) base term, each with its own odd multiplier so no stream can
    /// ever alias another. PostSeed mirrors the existing formula inlined in
    /// SimulationFacade/ScorePreviewCalculator verbatim -- exposed here so new code
    /// shares one source of truth instead of a third inlined copy.
    /// </summary>
    public static class CreationRng
    {
        public static ulong PostSeed(int gameSeed, int postIndex)
        {
            return (ulong)gameSeed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex + 1) * 0xD1B54A32D192ED03UL;
        }

        public static ulong CraftSeed(int gameSeed, int postIndex)
        {
            return (ulong)gameSeed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex + 1) * 0xC2B2AE3D27D4EB4FUL;
        }

        public static ulong CardSeed(int gameSeed, int postIndex)
        {
            return (ulong)gameSeed * 0x9E3779B97F4A7C15UL + (ulong)(postIndex + 1) * 0x27BB2EE687B0B0FDUL;
        }
    }
}
