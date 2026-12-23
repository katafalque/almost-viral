namespace Game.Presentation.Room
{
    /// <summary>Percent-of-diorama-box placement for one sprite element (SPEC-pixel-pivot-phase4
    /// §2.2). Pure data — <see cref="RoomDioramaView"/> applies these to USS left/top/width/height.</summary>
    public readonly struct DioramaRect
    {
        public readonly float LeftPercent;
        public readonly float TopPercent;
        public readonly float WidthPercent;
        public readonly float HeightPercent;

        public DioramaRect(float leftPercent, float topPercent, float widthPercent, float heightPercent)
        {
            LeftPercent = leftPercent;
            TopPercent = topPercent;
            WidthPercent = widthPercent;
            HeightPercent = heightPercent;
        }
    }

    /// <summary>
    /// Room-grid constants and the anchor-table -&gt; UI Toolkit percent conversion
    /// (SPEC-pixel-pivot-phase4 §2.2, §2.3). Pure C#, testable — no UnityEngine dependency.
    /// </summary>
    public static class RoomAnchors
    {
        /// <summary>Room grid width/height in room px (the authored 258x559 room canvas).</summary>
        public const int RoomW = 258;
        public const int RoomH = 559;

        /// <summary>Idle feet bottom row, room grid (§2.3).</summary>
        public const float FloorAnchorRoomY = 445f;

        /// <summary>Standing character content height in room px (bbox rows 6..196).</summary>
        public const float StandingContentHeightPx = 196f;

        /// <summary>Shared canvasY for every standing animation (idle/walk/selfie/thinking):
        /// 445 - 196 = 249 — guarantees zero vertical hop between states (§3.4).</summary>
        public const float StandingCanvasY = FloorAnchorRoomY - StandingContentHeightPx;

        private const float FeetTargetFraction = 0.568f;
        private const float HeadAnchorRoomY = 255f;
        private const float TopBarHeightPx = 91f;

        /// <summary>Converts an anchor-table entry (canvas-top-left offset + size, in room px)
        /// into percent-of-diorama-box left/top/width/height.</summary>
        public static DioramaRect ToPercent(int ax, int ay, int w, int h)
        {
            float left = ax / (float)RoomW * 100f;
            float top = ay / (float)RoomH * 100f;
            float width = w / (float)RoomW * 100f;
            float height = h / (float)RoomH * 100f;
            return new DioramaRect(left, top, width, height);
        }

        /// <summary>Runtime diorama-box top offset (USS px) for a panel of the given size.
        /// Cover-scales room width to panel width, then grounds the idle feet row at
        /// <see cref="FeetTargetFraction"/> of panel height, clamped so the head never goes
        /// behind the top bar on very short (4:3-ish) panels.</summary>
        public static float DioramaTop(float panelWidth, float panelHeight)
        {
            float s = panelWidth / RoomW;
            float topRaw = FeetTargetFraction * panelHeight - FloorAnchorRoomY * s;
            float headClamp = TopBarHeightPx - HeadAnchorRoomY * s;
            return topRaw > headClamp ? topRaw : headClamp;
        }
    }
}
