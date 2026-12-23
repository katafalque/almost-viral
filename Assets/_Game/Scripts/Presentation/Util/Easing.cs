using UnityEngine;

namespace Game.Presentation.Util
{
    /// <summary>Small easing helpers for juice tweens. No allocations.</summary>
    public static class Easing
    {
        public static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        public static float EaseOutCubic(float t)
        {
            float f = Clamp01(t) - 1f;
            return f * f * f + 1f;
        }

        /// <summary>Symmetric slow-fast-slow ease, used for ambient (non-impact)
        /// transitions like idle-pose crossfades where a front-loaded ease-out would
        /// read as a "snap" rather than a gentle dissolve.</summary>
        public static float EaseInOutSine(float t)
        {
            float c = Clamp01(t);
            return -(Mathf.Cos(Mathf.PI * c) - 1f) / 2f;
        }

        /// <summary>Overshoot-then-settle ease (juice-game-feel: "pop" feedback), used only for
        /// the selfie sparkle scale-in (SPEC-pixel-pivot-phase4 §5.2/§5.3) — every other ambient
        /// FX scale-in stays on the gentler <see cref="EaseOutCubic"/>.</summary>
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = Clamp01(t) - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }
}
