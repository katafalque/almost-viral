using System;

namespace Game.Presentation.Room
{
    /// <summary>Percent-of-645x560-canvas placement for one room-v2 element
    /// (SPEC-room-v2.md §2.2). Pure data — <see cref="RoomDioramaView"/> applies these
    /// to USS left/top/width/height. Mirrors <see cref="DioramaRect"/> for the v2 canvas.</summary>
    public readonly struct RoomRectPercent
    {
        public readonly float LeftPercent;
        public readonly float TopPercent;
        public readonly float WidthPercent;
        public readonly float HeightPercent;

        public RoomRectPercent(float leftPercent, float topPercent, float widthPercent, float heightPercent)
        {
            LeftPercent = leftPercent;
            TopPercent = topPercent;
            WidthPercent = widthPercent;
            HeightPercent = heightPercent;
        }
    }

    /// <summary>
    /// Room-v2 panoramic canvas metrics (SPEC-room-v2.md §2.2). Pure static presentation
    /// math — no UnityEngine types in any signature (the SafeAreaMetrics/RoomAnchors
    /// precedent) so Game.Tests exercises it in EditMode with zero asmdef work.
    /// Anchor semantics: x = prop base CENTRE-x, y = prop bottom edge (centre-bottom),
    /// in the 645x560 native canvas. Supersedes <see cref="RoomAnchors"/> (left as
    /// dead-but-green code per F5).
    /// </summary>
    public static class RoomV2Metrics
    {
        public const int CanvasW = 645;
        public const int CanvasH = 560;
        public const int ViewportW = 258;
        public const float CamMinX = 0f;
        public const float CamMaxX = CanvasW - ViewportW; // 387

        /// <summary>Standing feet row (F11).</summary>
        public const float CharacterFloorY = 470f;

        /// <summary>Phase-3 seam (§10): panel-y where room art stops and the pip dock may begin.</summary>
        public const float FrontReserveTopY = 475f;

        /// <summary>Feet row as fraction of panel height (F8).</summary>
        public const float FloorFraction = 0.839f;

        /// <summary>Every character animation canvas is 204x204.</summary>
        public const int CharCanvasSize = 204;

        /// <summary>Idle alpha-bbox centre-x (bbox 66..139 per scale_contract.md).</summary>
        public const int CharContentCentreX = 102;

        /// <summary>Idle alpha-bbox bottom row (verified at import — see §6 cross-check).</summary>
        public const int CharContentBottomY = 197;

        public static float Scale(float panelWidth) => panelWidth / ViewportW;

        public static float DioramaWidthPx(float panelWidth) => CanvasW * Scale(panelWidth);

        public static float DioramaHeightPx(float panelWidth) => CanvasH * Scale(panelWidth);

        /// <summary>Diorama-box top offset (USS px): floor line grounded at
        /// <see cref="FloorFraction"/> of panel height, clamped so there is never a gap
        /// below the floor (lo, bottom-aligned) nor above the ceiling (hi = 0).</summary>
        public static float DioramaTopPx(float panelWidth, float panelHeight)
        {
            float s = Scale(panelWidth);
            float raw = FloorFraction * panelHeight - CharacterFloorY * s;
            float lo = panelHeight - CanvasH * s;
            const float hi = 0f;
            if (raw < lo) return lo;
            if (raw > hi) return hi;
            return raw;
        }

        /// <summary>Camera pan as a style.translate x, rounded to whole DEVICE px so a
        /// moving 645-wide background never sub-pixel shimmers. Always ≤ 0.</summary>
        public static float TranslateXPx(float camNativeX, float panelWidth)
        {
            return -(float)Math.Round(camNativeX * Scale(panelWidth));
        }

        /// <summary>Centre-bottom anchor + sprite size → percent-of-645x560 rect.</summary>
        public static RoomRectPercent ToPercent(float centreX, float baseY, float w, float h)
        {
            return new RoomRectPercent(
                (centreX - w / 2f) / CanvasW * 100f,
                (baseY - h) / CanvasH * 100f,
                w / CanvasW * 100f,
                h / CanvasH * 100f);
        }

        /// <summary>Top-left anchor variant — garland_rail only (the one non-centre-bottom
        /// anchor in the room, exactly as anchors.json has it).</summary>
        public static RoomRectPercent ToPercentTopLeft(float left, float top, float w, float h)
        {
            return new RoomRectPercent(
                left / CanvasW * 100f,
                top / CanvasH * 100f,
                w / CanvasW * 100f,
                h / CanvasH * 100f);
        }

        public static float NativeXToPanelX(float nativeX, float camNativeX, float panelWidth)
        {
            return (nativeX - camNativeX) * Scale(panelWidth);
        }

        public static float NativeYToPanelY(float nativeY, float panelWidth, float panelHeight)
        {
            return DioramaTopPx(panelWidth, panelHeight) + nativeY * Scale(panelWidth);
        }
    }
}
