namespace Game.Core
{
    /// <summary>
    /// Pure, integer-only income math. See SPEC-money-gear.md §2.1/§2.4. No float/double
    /// ever touches a cash value.
    /// </summary>
    public static class EconomyMath
    {
        /// <summary>
        /// RateMicrosPerLike(F) = RateMicrosBase + floor(RateMicrosBonus * F / (F + RateHalfFollowers)).
        /// The (long) cast on the multiplication is mandatory — RateMicrosBonus * F
        /// overflows a 32-bit int at F >= 23,861 (90000 * 23861 > int.MaxValue).
        /// </summary>
        public static int RateMicrosPerLike(int followers, EconomyConfig eco)
        {
            long bonus = (long)eco.RateMicrosBonus * followers / (followers + (long)eco.RateHalfFollowers);
            return eco.RateMicrosBase + (int)bonus;
        }

        /// <summary>
        /// Credits one completed post-day's cash. micros = dayLikes * rate + pendingMicros;
        /// cash = floor(micros / 1e6); pendingMicros is updated in place to the remainder
        /// (0..999,999) and returned cash is always &gt;= 0. Rounding is floor, always.
        /// </summary>
        public static long CreditDay(int dayLikes, int followers, ref int pendingMicros, EconomyConfig eco)
        {
            int rate = RateMicrosPerLike(followers, eco);
            long micros = (long)dayLikes * rate + pendingMicros;
            long cash = micros / 1_000_000L;
            pendingMicros = (int)(micros % 1_000_000L);
            return cash;
        }
    }
}
