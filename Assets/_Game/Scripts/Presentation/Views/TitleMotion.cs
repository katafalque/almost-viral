using System;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Pure static title-screen ambient motion math (SPEC-title-screen.md §4, §8). No
    /// UnityEngine reference so it is directly EditMode-testable (T13-T15).
    /// <see cref="Views.TitleScreenView"/> is the only caller and owns all UI Toolkit
    /// style assignment.
    /// </summary>
    public static class TitleMotion
    {
        public const float WordmarkBobPeriodSeconds = 3.2f;
        public const float WordmarkBobAmplitudeUiPx = 10f;
        public const float BreathPeriodSeconds = 6.0f;
        public const float HeartSpawnIntervalSeconds = 1.4f;
        public const int HeartSpawnPointCount = 6;

        private static readonly float[] HeartSpawnPointsX = { 28f, 232f, 44f, 216f, 18f, 240f };
        private static readonly float[] HeartSpawnPointsY = { 400f, 380f, 300f, 320f, 340f, 430f };

        /// <summary>M1: wordmark stepped bob, quantized to whole native pixels (multiples of
        /// 5 UI px). Round-half-away-from-zero, NOT Mathf.RoundToInt's banker's rounding.</summary>
        public static int WordmarkBobOffsetUiPx(float elapsedSeconds)
        {
            double raw = WordmarkBobAmplitudeUiPx * Math.Sin(2.0 * Math.PI * elapsedSeconds / WordmarkBobPeriodSeconds);
            double steps = raw / 5.0;
            double roundedSteps = steps >= 0.0 ? Math.Floor(steps + 0.5) : Math.Ceiling(steps - 0.5);
            return (int)(roundedSteps * 5.0);
        }

        /// <summary>M3: 0..1 breath cycle, exactly 0 at t = 0.</summary>
        public static float BreathU(float elapsedSeconds)
        {
            double cos = Math.Cos(2.0 * Math.PI * elapsedSeconds / BreathPeriodSeconds);
            return (float)(0.5 - 0.5 * cos);
        }

        /// <summary>M3: quantized key-art tint bytes (33 levels) derived from <see cref="BreathU"/>.</summary>
        public static void KeyartTintBytes(float elapsedSeconds, out byte g, out byte b)
        {
            float u = BreathU(elapsedSeconds);
            float step = (float)((int)(u * 32f + 0.5f)) / 32f;
            g = (byte)(255 - (int)(5f * step + 0.5f));
            b = (byte)(255 - (int)(13f * step + 0.5f));
        }

        /// <summary>M2: fixed 6-entry spawn table (native poster px, centre coords), cycled by
        /// <paramref name="spawnIndex"/> % <see cref="HeartSpawnPointCount"/>. No RNG.</summary>
        public static void HeartSpawnPoint(int spawnIndex, out float nativeX, out float nativeY)
        {
            int i = ((spawnIndex % HeartSpawnPointCount) + HeartSpawnPointCount) % HeartSpawnPointCount;
            nativeX = HeartSpawnPointsX[i];
            nativeY = HeartSpawnPointsY[i];
        }
    }
}
