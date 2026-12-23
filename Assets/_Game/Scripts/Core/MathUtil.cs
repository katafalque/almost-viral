using System;

namespace Game.Core
{
    /// <summary>
    /// Pure math helpers shared across the simulation. No UnityEngine references.
    /// </summary>
    public static class MathUtil
    {
        /// <summary>
        /// Rounds half away from zero (i.e. 0.5 -> 1, -0.5 -> -1), unlike
        /// System.Math.Round's default banker's rounding.
        /// </summary>
        public static double RoundHalfAway(double value)
        {
            return value >= 0.0
                ? Math.Floor(value + 0.5)
                : Math.Ceiling(value - 0.5);
        }
    }
}
