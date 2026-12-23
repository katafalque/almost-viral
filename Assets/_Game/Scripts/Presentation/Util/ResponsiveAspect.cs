using UnityEngine.UIElements;

namespace Game.Presentation.Util
{
    /// <summary>
    /// C#-driven aspect-ratio breakpoint (responsive-ui-design skill's "Breakpoint
    /// Controller" pattern, adapted from width breakpoints to aspect ratio): toggles a
    /// "--compact" USS class on a screen root when the panel's aspect ratio is 4:3 or
    /// squarer than the 9:19.5 portrait reference, so sheets with a flexible character
    /// viewport (Home, Score preview) can pin their top edge higher instead of the
    /// character being fully covered. Wired via GeometryChangedEvent — zero per-frame
    /// polling cost, only re-evaluates on actual panel resize.
    /// </summary>
    public static class ResponsiveAspect
    {
        // 4:3 == 1.333..; anything with a squarer (smaller) height/width ratio than
        // the 430:932 (~2.167) portrait reference counts as "compact".
        private const float CompactAspectThreshold = 4f / 3f + 0.05f;

        public static void Bind(VisualElement root)
        {
            root.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                float w = evt.newRect.width;
                float h = evt.newRect.height;
                if (w <= 0f || h <= 0f) return;

                bool compact = (h / w) <= CompactAspectThreshold;
                root.EnableInClassList("compact", compact);
            });
        }
    }
}
