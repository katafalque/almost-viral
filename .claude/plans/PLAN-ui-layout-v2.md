# PLAN: UI Layout v2 — App-Shell (Instagram-style)

**Executor:** Orchestrator. Specialists: sprite-artist (new nav assets), unity-implementer (layout restructure). This fixes LAYOUT, not skin — the pixel kit stays; the screen real-estate model changes. No Game.Core or view-model logic changes.

## Target layout (the contract)

**Home = the room, full-bleed.** The room + character own the whole screen behind slim bars. No permanent feed panel.

**Top bar (slim, ONE row, fixed height ~56pt):**
- Left: avatar frame + `@handle`
- Right: two stat chips with ICONS not text labels — [followers-icon 225] [coin-icon $60]. The clipped "followers/cash" caption text is DELETED; icons carry the meaning.
- Energy pips move OUT of the top bar → small vertical or horizontal pip cluster anchored top-right BELOW the bar (or attached to the character nameplate) — implementer proposes placement in the mockup.
- Fit rules (hard): nothing clips, nothing overlaps, numbers use the K/M formatter, bar survives 19.5:9 and 4:3 + notch safe-area.

**Bottom nav bar (Instagram-style, fixed height ~64pt + home-indicator safe area):**
- 5 slots: **Home** (room) · **Feed** (recent posts) · **[ + CREATE ]** center, larger, primary-colored, breaks the bar's top edge slightly (classic center-action) · **Shop** · **Profile/Stats** (v1: followers, total likes, posts count, milestones placeholder).
- Icons from the pixel kit language, active/inactive states (filled vs outline + accent underline dot).

**Feed = its own screen** (tab): the existing post cards list, now full-height, opened via the Feed tab. Live-curve posts show a small "live" badge in the feed.
**Shop = its own screen** via tab (replaces the floating SHOP button — delete it).
**The "+30% reach" trend chip** moves to a small floating chip just above the bottom nav on Home (tappable → tooltip explaining the bonus), and appears inside the Create flow at topic selection where the decision actually happens.
**During a live post curve:** the live post view remains its own screen (unchanged), but Home shows a subtle "curve running" indicator chip (day n/14) above the nav — tap → live view.

## Phase 1 — Assets + mockup (sprite-artist)

1. Generate: bottom nav bar strip (9-slice), 5 nav icons in active+inactive states (home, feed/grid, shop/bag, profile/person; center + button as its own larger asset with pressed state), stat chip icons (follower/person-heart, coin), small live-badge and reach-chip frames. Same pixel density/palette as the kit; alpha verified; no baked text.
2. Full-screen MOCKUP composites over the current game screenshot: Home with new top bar + bottom nav (empty stage shining), Feed screen, and the top-bar close-up proving nothing clips at 1290×2796 AND at 4:3.

**Gate (human):** approve the mockups — this is the one decision point; everything after is execution.

## Phase 2 — Restructure (unity-implementer)

Required skills (name in brief; report what was applied): `ui-toolkit-modern`, `mvvm-binding-system`, `responsive-ui-design`, `state-machine-architect` (screen/tab navigation state), `juice-game-feel`.
1. Screen manager: tab navigation (Home/Feed/Shop/Profile as switchable screens, Create as modal flow over any tab). Existing screens re-parented, not rewritten; MVVM bindings untouched.
2. Rebuild top bar per contract (icons, formatter, safe-area); delete caption labels; place energy pips per approved mockup.
3. Bottom nav with active states + tab-switch juice (subtle bounce on select, center + pulse when energy full); delete the old SHOP floating button and the permanent feed panel.
4. Trend chip + live-curve chip per contract.
5. Evidence: screenshot per tab at both aspect ratios + one with a live curve running + top-bar close-up with 6-digit follower count (proves formatter + fit).

**Gate:** all screens reachable via nav, nothing clips at any tested aspect/notch, full flow playable (create → live → feed shows the post), tests green, console clean.

## Phase 3 — Acceptance

- [ ] Home shows room full-bleed; the only chrome is two slim bars + at most two small chips.
- [ ] Top bar: zero clipped/overlapping elements with 1M followers and $999K cash test values.
- [ ] Feed/Shop/Profile live in tabs; center + opens Create from anywhere.
- [ ] Feels like a mobile app: thumb-only navigation, every tap target ≥44pt.
- [ ] Old layout elements archived in UXML history (git), STATUS.md updated with before/after screenshots.

## Out of scope

New features, Profile screen depth beyond v1 stats, notifications/badging on tabs, skin changes to existing kit assets, sound.
