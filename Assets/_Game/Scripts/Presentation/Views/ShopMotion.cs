using System;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Pure static insufficient/locked row shake math (SPEC-shop-room.md §6 J3), mirroring
    /// <see cref="TitleMotion"/>. No UnityEngine reference so it is directly EditMode-testable
    /// (T13/test 13). <see cref="ShopScreenView"/> is the only caller.
    /// </summary>
    public static class ShopMotion
    {
        public const float ShakeDurationSeconds = 0.24f;
        public const float ShakeAmplitudeUiPx = 15f; // 3 native px x5
        public const int ShakeOscillations = 3;

        /// <summary>Decaying, 5px-quantized shake offset (round-half-away-from-zero, matching
        /// TitleMotion's wordmark bob) — keeps the row on the native pixel grid.</summary>
        public static int ShakeOffsetUiPx(float elapsedSeconds)
        {
            if (elapsedSeconds >= ShakeDurationSeconds) return 0;

            double decay = 1.0 - elapsedSeconds / ShakeDurationSeconds;
            double raw = ShakeAmplitudeUiPx * decay *
                         Math.Sin(2.0 * Math.PI * ShakeOscillations * elapsedSeconds / ShakeDurationSeconds);

            double steps = raw / 5.0;
            double roundedSteps = steps >= 0.0 ? Math.Floor(steps + 0.5) : Math.Ceiling(steps - 0.5);
            return (int)(roundedSteps * 5.0);
        }
    }
}
