# Phase 3 item 1 — banner variant decision (implementer, delegated gate criterion)

Both variants were built live in the same Play session on the reference panel
(1290x2796, panel px == device px 1:1) and measured via worldBound dumps
(harness-log.txt). Shared base: ONE-row banner, 84px band (ui_topbar.png 28 native
x3 integer scale), flush at the very top edge.

| Variant | Layout | Measured geometry | Total vertical HUD cost |
|---|---|---|---|
| **A — clock MERGED into the row** | avatar + @handle left; [moon/sun + "D284 00:00"] + followers + cash chips right, all in the 84px band | banner (0,0,1290,84); clock chip in-row (584..859, y14..70); follower chip (871..1042); cash chip (1054..1278) | **84 px** |
| B — clock DOCKED under right edge | same row minus clock; clock chip absolute under the banner's right edge | banner (0,0,1290,84); clock chip (1003..1278, y92..148) | **148 px** on the right column (84 + 8 gap + 56 chip) |

**Decision: VARIANT A** — the plan's stated criterion is "whichever costs less
height"; A costs 84px vs B's 148px, and the stress capture
(`stress_1p2M_999K_home.png`: 1.2M followers / $999.0K / "D284 00:00" moon chip)
shows nothing clipping in the merged row, so the cheaper variant is also feasible.
B's mockup styling (.hud-bar--clock-docked) was stripped from HudBar.uss after the
decision; captures: `variantA_home.png`, `variantB_home.png`.

Height acceptance: 84 = exactly 60% of the previous 140px band (plan: reduce
~35-40%, acceptance <= ~60%) — pinned by
`HudDockMetricsTests.Banner_SlimmedToAtMostSixtyPercentOfPreviousHeight`.
Clock format compacted "D3 · 15:00" -> "D3 15:00" (UIRootController.RefreshClockChip)
per the plan's own compact form "D24 09:00".
