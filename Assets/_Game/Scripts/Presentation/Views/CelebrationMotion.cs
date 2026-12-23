using Game.Core;
using Game.Presentation.Util;

namespace Game.Presentation.Views
{
    /// <summary>SPEC-milestones.md §7.4: pure confetti-plan + pop-scale math (the
    /// ShopMotion/TitleMotion precedent, F0.11) — System.Math + Game.Core.DeterministicRng
    /// only, directly EditMode-testable (tests 26-27). MilestoneCardView/RoomDioramaView
    /// are the only callers and own all UI Toolkit style assignment.</summary>
    public static class CelebrationMotion
    {
        public readonly struct ConfettiPiece
        {
            public readonly float XNormalized;
            public readonly float DelaySeconds;
            public readonly float FallSeconds;
            public readonly float SwayAmplitude;
            public readonly int SpriteIndex;

            public ConfettiPiece(float xNormalized, float delaySeconds, float fallSeconds, float swayAmplitude, int spriteIndex)
            {
                XNormalized = xNormalized;
                DelaySeconds = delaySeconds;
                FallSeconds = fallSeconds;
                SwayAmplitude = swayAmplitude;
                SpriteIndex = spriteIndex;
            }
        }

        private const int DelayDivisor = 16; // §7.4: delay_i = 0.35 * i / 16, fixed regardless of count.
        private const float DelaySpanSeconds = 0.35f;

        /// <summary>Deterministic, bounded (count &lt;= hard cap enforced by the caller's
        /// pool); one RNG draw per piece drives X/Fall/Sway together (§7.4 formulas each
        /// read a single "u").</summary>
        public static ConfettiPiece[] BuildConfettiPlan(int count, ulong seed)
        {
            var pieces = new ConfettiPiece[count];
            var rng = new DeterministicRng(seed);

            for (int i = 0; i < count; i++)
            {
                double u = rng.NextDouble();

                float x = (float)(0.08 + 0.84 * u);
                float delay = DelaySpanSeconds * i / DelayDivisor;
                float fall = (float)(1.6 + 0.6 * u);
                float sway = (float)(0.01 + 0.02 * u);
                int spriteIndex = i % 3;

                pieces[i] = new ConfettiPiece(x, delay, fall, sway, spriteIndex);
            }

            return pieces;
        }

        /// <summary>t in [0,1] over the plaque pop's own 0.35s duration.</summary>
        public static float DecorPopScale(float t)
        {
            if (t <= 0.55f)
            {
                return Lerp(0.00f, 1.15f, Easing.EaseOutCubic(t / 0.55f));
            }
            return Lerp(1.15f, 1.00f, Easing.EaseOutCubic((t - 0.55f) / 0.45f));
        }

        /// <summary>t in [0,1] over the title pop's own 0.30s duration.</summary>
        public static float TitlePopScale(float t)
        {
            if (t <= 0.50f)
            {
                return Lerp(1.00f, 1.15f, Easing.EaseOutCubic(t / 0.50f));
            }
            return Lerp(1.15f, 1.00f, Easing.EaseOutCubic((t - 0.50f) / 0.50f));
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
