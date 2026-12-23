using System;
using Game.Presentation.Room;

namespace Game.Presentation.Views
{
    /// <summary>
    /// PLAN-room-hud-v2 Phase 3: pure static layout math for the slimmed HUD banner and
    /// the bottom-left dock (above the nav, beside the shell-chip row) — SPEC-economy-
    /// time.md §3.3: now the wallet-delta dock, geometry unchanged. No UnityEngine
    /// types in any signature (the RoomV2Metrics/SafeAreaMetrics precedent) so
    /// Game.Tests exercises it in EditMode.
    /// </summary>
    public static class HudDockMetrics
    {
        /// <summary>Slimmed banner band height (panel px): ui_topbar.png is 28 native px
        /// rendered at an exact 3x integer scale (28x3 = 84) so the pixel frame stays
        /// crisp — no vertical 9-slice squash of the avatar socket. 84 = 60% of the
        /// pre-Phase-3 140px band (plan item 3: reduce ~35-40%; acceptance: &lt;= ~60%).</summary>
        public const float BannerBandPx = 84f;

        /// <summary>Pre-Phase-3 banner band height, kept only so the acceptance ratio
        /// is test-pinned against drift.</summary>
        public const float LegacyBannerBandPx = 140f;

        /// <summary>Dock capsule height (16px padding + 60px content track + padding,
        /// matching the shell-chip capsule height family).</summary>
        public const float DockHeightPx = 80f;

        /// <summary>Dock x (USS .hud-bar__energy-dock left) — pinned here for tests and
        /// for the shell-chip row offset derivation (AppShellView).</summary>
        public const float DockLeftPx = 30f;

        /// <summary>Dock capsule width: 16 pad + 160 track (4 x 40px pips) + 16 pad.</summary>
        public const float DockWidthPx = 192f;

        /// <summary>AppShell .chip-hit's pre-Phase-3 bottom offset (bottom: 199px + safe
        /// bottom) — the dock now occupies that row and the shell chips moved one row up
        /// (see <see cref="ChipRowBottomOffsetPx"/>).</summary>
        public const float NavChipBottomOffsetPx = 199f;

        /// <summary>Vertical centering inset of the 80px chip capsule inside the
        /// .chip-hit's 132px min-height box: (132 - 80) / 2.</summary>
        public const float ChipCapsuleInsetPx = 26f;

        /// <summary>Gap between the dock capsule top and the shell-chip capsule bottom.</summary>
        public const float DockChipGapPx = 8f;

        /// <summary>Shell-chip (.chip-hit) bottom offset after Phase 3: the chips sit one
        /// row above the dock (199 + 80 dock + 8 gap = 287). AppShellView.SetSafeBottom
        /// adds the device safe-bottom inset on top.</summary>
        public const float ChipRowBottomOffsetPx =
            NavChipBottomOffsetPx + DockHeightPx + DockChipGapPx; // 287

        /// <summary>
        /// Panel-space y of the energy dock capsule's top edge. Preferred home: the old
        /// shell-chip capsule row (vertically centered where the chips used to sit),
        /// directly above the nav. Clamped so the dock NEVER rises above the room-art
        /// seam (RoomV2Metrics.FrontReserveTopY = native 475 — panel-y where room art
        /// ends and the reserved floor strip begins): on cramped aspects (4:3) the dock
        /// slides DOWN to the seam instead of covering room art.
        /// </summary>
        public static float DockTopPx(float panelWidth, float panelHeight, float safeBottom)
        {
            float seam = RoomV2Metrics.NativeYToPanelY(
                RoomV2Metrics.FrontReserveTopY, panelWidth, panelHeight);
            float preferred = panelHeight - safeBottom
                - NavChipBottomOffsetPx - ChipCapsuleInsetPx - DockHeightPx;
            return Math.Max(seam, preferred);
        }
    }
}
