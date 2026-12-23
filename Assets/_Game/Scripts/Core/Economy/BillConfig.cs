namespace Game.Core.Economy
{
    /// <summary>SPEC-economy-income.md §3.1.</summary>
    public readonly struct BillTier
    {
        public readonly int MinFollowers;
        public readonly long Amount;
        public readonly string Id;

        public BillTier(int minFollowers, long amount, string id)
        {
            MinFollowers = minFollowers;
            Amount = amount;
            Id = id;
        }
    }

    /// <summary>SPEC-economy-income.md §3.1. Frozen fixture via Default() (project policy
    /// F3) -- the shipped balance lives in BillConfig.asset.</summary>
    public sealed class BillConfig
    {
        public int DaysPerBillCycle = 7;
        public int FirstBillDay = 7;
        public int ConsequenceDays = 7;
        public int ConsequencePermille = 900;
        public int CoverageMarginPermille = 1250;

        /// <summary>§8 (Presentation, out of scope this dispatch): the two-day-out amber
        /// warning threshold. Kept as a named field, not a magic number, even though
        /// nothing reads it yet.</summary>
        public int WarningDays = 2;

        public BillTier[] Tiers = System.Array.Empty<BillTier>();

        /// <summary>The tier amount for a given follower count -- the tier with the
        /// greatest MinFollowers &lt;= followers. 0 if Tiers is empty.</summary>
        public long TierAmountFor(int followers)
        {
            long amount = 0;
            int bestMin = -1;
            foreach (BillTier t in Tiers)
            {
                if (t.MinFollowers <= followers && t.MinFollowers > bestMin)
                {
                    bestMin = t.MinFollowers;
                    amount = t.Amount;
                }
            }
            return amount;
        }

        public static BillConfig Default()
        {
            return new BillConfig
            {
                DaysPerBillCycle = 7,
                FirstBillDay = 7,
                ConsequenceDays = 7,
                ConsequencePermille = 900,
                CoverageMarginPermille = 1250,
                WarningDays = 2,
                Tiers = new[]
                {
                    new BillTier(0, 40, "bill_room_and_wifi"),
                    new BillTier(2000, 80, "bill_better_internet"),
                    new BillTier(10000, 130, "bill_actual_studio"),
                },
            };
        }
    }
}
