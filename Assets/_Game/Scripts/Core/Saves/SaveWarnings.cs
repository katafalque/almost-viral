namespace Game.Core.Saves
{
    /// <summary>
    /// SPEC-economy-migration.md §5: the energy-&gt;cash migration gift is carried
    /// through <see cref="LoadResult"/>.Warnings rather than a new save key (F-D2).
    /// Pure string formatting/parsing, unit-tested here — Presentation never handles
    /// the raw literal.
    /// </summary>
    public static class SaveWarnings
    {
        private const string EnergyGiftPrefix = "energy-converted-to-cash:";

        public static string EnergyGift(long cash) => $"{EnergyGiftPrefix}{cash}";

        public static bool TryParseEnergyGift(string warning, out long cash)
        {
            cash = 0;
            if (string.IsNullOrEmpty(warning) || !warning.StartsWith(EnergyGiftPrefix)) return false;
            string tail = warning.Substring(EnergyGiftPrefix.Length);
            return long.TryParse(tail, out cash);
        }
    }
}
