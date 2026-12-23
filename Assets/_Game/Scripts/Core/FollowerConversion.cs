using System;

namespace Game.Core
{
    /// <summary>
    /// Runs once per completed post-day (not per tick). See SPEC-first-playable.md §4.
    /// </summary>
    public static class FollowerConversion
    {
        public static double QualityBonus(int scoreSum, BalanceConfig cfg)
        {
            return cfg.ConversionQualityFloor + cfg.ConversionQualityGain * (scoreSum / 30.0);
        }

        public static double Rate(int followers, BalanceConfig cfg)
        {
            return cfg.ConversionBaseRate * cfg.ConversionSoftCap / (cfg.ConversionSoftCap + followers);
        }

        /// <summary>
        /// Applies day <paramref name="dayIndex"/> (0-based) of <paramref name="piece"/>.
        /// Evaluates PendingFollowerFraction += DailyLikes[d] * rate(state.Followers) * qualityBonus
        /// in exactly that left-to-right order — do not pre-multiply or reorder terms,
        /// the fractional-carry worked examples depend on the exact float rounding.
        /// </summary>
        public static void ApplyDay(
            GameState state,
            ContentPiece piece,
            int dayIndex,
            BalanceConfig cfg,
            Action<int, int> onFollowersChanged = null)
        {
            double qualityBonus = QualityBonus(piece.ScoreSum, cfg);
            double rate = Rate(state.Followers, cfg);
            int likes = piece.DailyLikes[dayIndex];

            piece.PendingFollowerFraction += likes * rate * qualityBonus;
            int gained = (int)Math.Floor(piece.PendingFollowerFraction);
            piece.PendingFollowerFraction -= gained;
            piece.FollowersGained += gained;
            state.Followers += gained;

            if (gained > 0)
            {
                onFollowersChanged?.Invoke(state.Followers, gained);
            }
        }
    }
}
