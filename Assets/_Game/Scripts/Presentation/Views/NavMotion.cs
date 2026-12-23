namespace Game.Presentation.Views
{
    /// <summary>
    /// SPEC-ui-layout-v2.md §10.1 (NavMotionTests): pure tab-bounce and create-pulse
    /// scale math, mirroring <see cref="ShopMotion"/>/<c>TitleMotion</c>'s "no
    /// UnityEngine reference" convention (own local ease helpers, not
    /// <c>Game.Presentation.Util.Easing</c>, which pulls in <c>Mathf</c>) so this stays
    /// directly EditMode-testable. <see cref="AppShellView"/> is the only caller.
    /// </summary>
    public static class NavMotion
    {
        private const float BounceUpDuration = 0.4f;
        private const float BounceUpPeak = 0.18f;
        private const float BounceDownDuration = 0.6f;

        private const float PulsePeriodSeconds = 1.6f;
        private const float PulseAmplitude = 0.06f;

        /// <summary>Tab-select bounce: scale ramps 1.0 -&gt; 1.18 over the first 0.4s
        /// (ease-out-cubic), then settles 1.18 -&gt; 1.0 over the remaining 0.6s. Clamped
        /// to the [0,1] domain — a caller passing an elapsed time outside the bounce's
        /// own duration gets the boundary value, never extrapolation.</summary>
        public static float TabBounceScale(float t)
        {
            t = Clamp01(t);
            if (t < BounceUpDuration)
            {
                return 1f + BounceUpPeak * EaseOutCubic(t / BounceUpDuration);
            }
            return 1f + BounceUpPeak - BounceUpPeak * EaseOutCubic((t - BounceUpDuration) / BounceDownDuration);
        }

        /// <summary>Create-button "energy full" idle pulse: a gentle +/-6% breathing
        /// scale on a 1.6s period (cosine — no clamp, this is a looping tween driven by
        /// an ever-increasing elapsed-time argument).</summary>
        public static float CreatePulseScale(float elapsedSeconds)
        {
            double phase = 2.0 * System.Math.PI * elapsedSeconds / PulsePeriodSeconds;
            double wave = 0.5 - 0.5 * System.Math.Cos(phase);
            return 1f + PulseAmplitude * (float)wave;
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        private static float EaseOutCubic(float t)
        {
            float f = Clamp01(t) - 1f;
            return f * f * f + 1f;
        }
    }
}
