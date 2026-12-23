namespace Game.Core.Creation
{
    /// <summary>
    /// SPEC-content-gear.md §7: the PC editing-speed mechanic. CreationStageTicks are
    /// ints, so the only honest lever is which stage stops costing a tick. Reduction is
    /// applied from the LAST stage backward, and NEVER to Concept (index 0) -- Concept
    /// is the visible "the day starts moving" beat; a zero-tick session would make
    /// content instantaneous. Clamped to MaxReduction (mirrors
    /// CreationConfig.MaxStageTickReduction = 2) so a miscalculated upstream reduction
    /// can never zero the whole session.
    /// </summary>
    public static class CreationTicks
    {
        public const int MaxReduction = 2;

        public static int[] EffectiveStageTicks(int[] baseTicks, int reduction)
        {
            int clamped = reduction < 0 ? 0 : reduction > MaxReduction ? MaxReduction : reduction;
            var result = (int[])baseTicks.Clone();

            int remaining = clamped;
            for (int i = result.Length - 1; i >= 1 && remaining > 0; i--)
            {
                result[i] = 0;
                remaining--;
            }
            return result;
        }

        public static int TotalTicks(int[] baseTicks, int reduction)
        {
            int[] effective = EffectiveStageTicks(baseTicks, reduction);
            int total = 0;
            foreach (int t in effective) total += t;
            return total;
        }
    }
}
