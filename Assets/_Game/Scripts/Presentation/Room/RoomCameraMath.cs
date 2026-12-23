using System;

namespace Game.Presentation.Room
{
    /// <summary>
    /// Free-follow camera math for the room-v2 panorama (SPEC-room-v2.md §2.3): a
    /// ±36 px deadzone around the viewport centre plus exponential smoothing (no spring,
    /// zero overshoot). Pure static, no UnityEngine types — same testability precedent
    /// as <see cref="RoomV2Metrics"/>. The caller (RoomDioramaView) applies the
    /// snap-vs-follow rule: |Δfocus| &gt; <see cref="SnapThreshold"/> between frames ⇒
    /// teleport ⇒ <see cref="Snap"/>; otherwise <see cref="Follow"/>.
    /// </summary>
    public static class RoomCameraMath
    {
        /// <summary>Native px either side of viewport centre (F8).</summary>
        public const float DeadzoneHalfWidth = 36f;

        /// <summary>Exponential follow time constant, seconds (F8).</summary>
        public const float TauSeconds = 0.25f;

        /// <summary>Focus jump larger than this ⇒ teleport ⇒ snap.</summary>
        public const float SnapThreshold = 40f;

        private const float HalfViewport = RoomV2Metrics.ViewportW / 2f; // 129

        public static float Clamp(float camX)
        {
            if (camX < RoomV2Metrics.CamMinX) return RoomV2Metrics.CamMinX;
            if (camX > RoomV2Metrics.CamMaxX) return RoomV2Metrics.CamMaxX;
            return camX;
        }

        /// <summary>Centre the focus in the viewport, clamped to the canvas.</summary>
        public static float Snap(float focusNativeX) => Clamp(focusNativeX - HalfViewport);

        /// <summary>Deadzone rule: hold while the focus sits within ±36 px of the viewport
        /// centre; otherwise push just enough to bring it back to the deadzone edge.</summary>
        public static float DesiredCam(float focusNativeX, float camX)
        {
            float view = focusNativeX - camX;
            float d;
            if (view < HalfViewport - DeadzoneHalfWidth) d = focusNativeX - (HalfViewport - DeadzoneHalfWidth);
            else if (view > HalfViewport + DeadzoneHalfWidth) d = focusNativeX - (HalfViewport + DeadzoneHalfWidth);
            else d = camX;
            return Clamp(d);
        }

        /// <summary>Frame-rate-independent exponential approach toward
        /// <see cref="DesiredCam"/> — never overshoots.</summary>
        public static float Follow(float camX, float focusNativeX, float dtSeconds)
        {
            float d = DesiredCam(focusNativeX, camX);
            float k = 1f - (float)Math.Exp(-dtSeconds / TauSeconds);
            return Clamp(camX + (d - camX) * k);
        }
    }
}
