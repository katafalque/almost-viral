namespace Game.Presentation.Util
{
    /// <summary>SPEC-ui-layout-v2.md §6: panel-space (not screen-space) safe-area insets.
    /// Immutable value type — <see cref="SafeAreaMetrics.Compute"/> is the only producer.</summary>
    public readonly struct SafeAreaInsets
    {
        public readonly float Top;
        public readonly float Bottom;
        public readonly float Left;
        public readonly float Right;

        public SafeAreaInsets(float top, float bottom, float left, float right)
        {
            Top = top;
            Bottom = bottom;
            Left = left;
            Right = right;
        }

        public static readonly SafeAreaInsets Zero = new SafeAreaInsets(0f, 0f, 0f, 0f);
    }

    /// <summary>
    /// SPEC-ui-layout-v2.md §6: converts <c>Screen.safeArea</c> (screen px) into
    /// panel-space px — the panel is scaled relative to <c>Screen</c>, so a percent-of-panel
    /// insets approach (responsive-ui-design skill's default) would be wrong; this
    /// project's UI Toolkit panel is not 1:1 with the physical screen at every aspect.
    /// Pure static, engine-free (takes floats, never <c>Rect</c>/<c>Screen</c> directly)
    /// so it is directly EditMode-testable. <see cref="UIRootController"/> is the only
    /// caller, computed once in Start() and on the panel root's GeometryChangedEvent.
    /// </summary>
    public static class SafeAreaMetrics
    {
        /// <summary>Returns all-zero when any dimension is &lt;= 0 (editor first frame,
        /// before the panel/screen have laid out).</summary>
        public static SafeAreaInsets Compute(
            float screenW, float screenH,
            float safeX, float safeY, float safeW, float safeH,
            float panelW, float panelH)
        {
            if (screenW <= 0f || screenH <= 0f || panelW <= 0f || panelH <= 0f) return SafeAreaInsets.Zero;

            float top = (screenH - (safeY + safeH)) / screenH * panelH;
            float bottom = safeY / screenH * panelH;
            float left = safeX / screenW * panelW;
            float right = (screenW - (safeX + safeW)) / screenW * panelW;

            return new SafeAreaInsets(top, bottom, left, right);
        }
    }
}
