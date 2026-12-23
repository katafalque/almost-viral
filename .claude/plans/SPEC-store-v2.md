# SPEC-store-v2.md — The Store: Gear / Characters / Bills (PLAN-platforms-roster-store, Stage 1 item 3)

**Status:** ready for implementer. **§4's plan deviation was APPROVED by the human at the Stage 1 gate, 2026-08-26, and F-C1 was APPROVED NARROWED** (see the banner in §4.1). **Owns:** the three-tab Store screen, the Gear tab's signature ordering + shortfall state, the gear catalog expansion, the Characters tab and its Restore Purchases button, and the `ICharacterPurchaseFlow` extension Stage 5 fills in. **Does not own:** `PlatformSO`/`CharacterSO`/`EntitlementRules` (Specs A/B — this spec *consumes* them), the character-select screen and its locked-card sheet (Spec B §7.1), Unity IAP itself (Stage 5), gear *prices for tiers 1–2* (SPEC-money-gear §3, human-approved, untouched). **Depends on:** SPEC-platform-archetypes (Spec A) · SPEC-character-roster (Spec B) · SPEC-money-gear §3/§4 · SPEC-content-gear §2/§3.1/§11/§12 · SPEC-economy-income · SPEC-economy-costs · SPEC-shop-room · SPEC-ui-layout-v2 §11.

*(Architect-authored 2026-08-26. Orchestrator rulings R1, R2, R4, R6, R7 applied. Spec A's §7.2 correction (1136) and Spec B's §5.2 correction (23 sites) are treated as authoritative; neither superseded number appears here.)*

---

## 0. Verified facts this is built on (every number below traces here)

| Fact | Source |
|---|---|
| Shipped Shop = one screen, `ScreenKind.Shop`, `ShellMode` tab mode: Close hidden, scrim `PickingMode.Ignore` | `Views/ShopScreenView.cs:45-59` |
| `ShopScreen.uxml` = `bills-section` (fixed, above) → `"GEAR SHOP"` label → `ScrollView name="shop-lines"` → footer | `UI/ShopScreen.uxml:7-27` |
| `BillsSectionView` queries **by name** off the same `shopRoot` (`bills-next-row`, `bills-next-label`, `bills-arrears-row`, `bills-arrears-label`, `bills-pay-button`, `bills-pay-label`, `bills-history-header`, `bills-history`) | `Views/BillsSectionView.cs:31-38`, `UIRootController.cs:549` |
| Bills is subscribed for the whole session; `ShopFlowState.Enter` only calls `RefreshBillsSection()` | `Flow/ShopFlowState.cs:17-26`, `UIRootController.cs:1344-1348` |
| `ShopRowState { Owned, Affordable, Insufficient, Locked }`; `ResolveState` order owned → tier-gap → cash | `ViewModels/ShopViewModel.cs:10, 215-221` |
| `RecomputeStates` raises `StatesChanged` **only if some row's `State` value changed** | `ShopViewModel.cs:194-212` |
| `ApplyRowState`: effect label = `LockHint` when Locked else `EffectText`; state label = `"OWNED"` else `PriceFormatted` | `ShopScreenView.cs:159-174` |
| `PriceFormatted = "$" + NumberFormatter.FormatExact(cost)`; `FormatExact` is `"N0"` invariant ⇒ `$1,440` | `ShopViewModel.cs:129`, `Util/NumberFormatter.cs:34-37` |
| **Unity 6000.5 ScrollView trap:** the `>` child-selector chain never matches; the shipped fix is a **descendant** selector on `.unity-scroll-view__content-container`, and the Bills block deliberately sits **outside** the ScrollView | `UI/ShopScreen.uss:27-31, 107-111` |
| Sheet geometry: `top: 84px` (banner band), `bottom: 380px` (nav 258 + safe 102 + 20) | `UI/ShopScreen.uss:16-21` |
| 4 gear lines, display names `Ring Light` / `Mic` / `Phone` / `PC / Editing`; 8 tiers | `Data/Gear/GearLine_*.asset` |
| Gear costs: ringlight 120/480, mic 150/600, phone 180/720, pc 210/840. **Every T2 is exactly 4 × its T1.** | `Data/Gear/*_t*.asset` |
| `AggregateEffort`: `BonusPoints`/`CategoryCapBonus`/`CategoryBaselineBonus` **SUM** across lines; `StageTickReduction` takes the **MAX**, then clamps to `CreationTicks.MaxReduction = 2` | `Core/Gear/GearEffects.cs:69-87` |
| `EffortBudget = 12 + gearBonusPoints + MasteryPointsByTier[tier]` (tier 3 ⇒ +3) | `Creation/CreationConfig.cs:72-74` |
| `CapFor(c) = min(MaxCategoryCap 8, BaseCategoryCap 6 + capBonus[c])`; Freshness 0 | `CreationConfig.cs:79-84` |
| `EffortYield = [0, 1.6, 3.0, 4.2, 5.2, 6.0, 6.6, 7.0, 7.2]`, saturating at index 8 | `CreationConfig.cs:31` |
| `raw_i = 1.0 + yield·affinity + format.bias + gear.baseline + mastery·weight + (jitter−0.5)`, round half away, clamp 1..10 | `Creation/CreationScoring.cs:59-73` |
| `S = clamp(round(3.0·Σ(w_i·score_i)/1000), 3, 30)`; Freshness weight locked 250, 4 authored weights sum 750 | `Scoring/ScoreWeighting.cs` |
| `m = 0.20 + 0.002·S²`; `r = 0.40F + a(40 + 22√F)`; **`r(10000, 1.0) = 6240` exactly** | `Core/LikeCurve.cs`, `Tests/LikeCurveTests.cs` |
| Cash rate µ$/like `= 60000 + floor(90000F/(F+4000))`; **`rate(10000) = 124285`** | `Economy/EconomyMath.cs`, SPEC-money-gear §2.4 W1 |
| `GearSO` fields: `_bonusPoints [0,3]`, four `_capBonus* [0,2]`, four `_baseline* [0,2]`, `_stageTickReduction [0,2]`; **no Freshness field**; `_cost > 0`, `_varianceDelta ≤ 0`, `_roomPropSpriteId` non-empty | `Data/GearSO.cs:27-36, 95-131` |
| `GearCatalogSO.OnValidate`: tiers contiguous `1..n`; every later-tier field **≥** its earlier-tier counterpart (monotonic, all 10 plan-path fields) | `Data/GearCatalogSO.cs:66-96` |
| Room props are driven by **`PropSlotSO._gearLineId` + `_tierPlacements`**, not by `GearLineSO._roomSlotId` (which is authored-and-unread — grep finds only its property declaration) | `Data/PropSlotSO.cs:43-57`, `Room/RoomDioramaView.cs:345-376` |
| `RoomSlotPlacement.Resolve(ownedTier, slot.TierSprites.Length, …)` is **generic in tier count** — a tier 3 renders with **zero code change** | `RoomDioramaView.cs:875-878` |
| `GearSO._roomPropAnchorRoomPx` is **DEAD** (room v2 — `PropSlotSO` owns anchors) | `Data/GearSO.cs:45-47` |
| 19 `PropSlot_*` assets exist (`pc_slot, mic_slot, phone_slot, ringlight_slot, desk_slot, chair_slot, shelf_slot, plant_slot, bed_slot, bed_front_slot, rug_slot, garland_rail, decor_1..7`) | `Data/Room/PropSlot_*.asset` |
| **SPEC-content-gear §11 lever 3 + §12:** the only remaining cap headroom is **Engagement**, "deliberately reserved for a future staff/mastery line"; "gear that touches Engagement" is explicitly **out of scope** | `SPEC-content-gear.md:195, 201` |
| **SPEC-money-gear §3.E F1:** the gear catalog is an early/mid-game sink only; past ~10K followers cash has no sink; the pre-registered fix is "a future **Tier 3** / staff plan" | `SPEC-money-gear.md:200` |
| SPEC-money-gear §3.D wall rules: **no ≥8-post gap with nothing newly affordable**, and **no single item costing >10 posts of income when it becomes the next target** | `SPEC-money-gear.md:195` |

---

## 1. Goal

The Shop becomes the Store: three tabs, two currencies, one wall between them. **Gear** is where the money you earned goes — now with a top tier per platform that finally gives late-game cash somewhere to land, ordered so your platform's signature lines are the first thing you see without a single line ever being hidden from you. **Characters** is where real money goes, and it buys exactly one thing: a face. It works with the plane in flight mode, it never mentions your cash, and it tells you which free character already plays the platform you're looking at. **Bills** is the screen you already have, moved one tab left and otherwise untouched.

---

## 2. Screen architecture

### 2.1 Decision: restructure in place, no renames

`ScreenKind.Shop`, `ShopFlowState`, `ShopScreenView`, `ShopViewModel`, `ShopScreen.uxml`, `ShopScreen.uss` all **keep their names**. "Store" is a display-layer word, authored in UXML (R1). Renaming would cost a `ScreenKind` churn (append-only rule), six GUID re-imports, and a `UIRootController` serialized rewire — for zero player-visible gain. **Rejected.**

### 2.2 File manifest

| Action | Path |
|---|---|
| **Archive (no git)** | `Assets/_Game/_retired/ShopScreen.uxml.pre-store-v2.txt` and `ShopScreen.uss.pre-store-v2.txt` — byte copies of the current files, SHA-256 of each recorded in `STATUS.md` before step 6 edits them. `.txt` so Unity imports them as inert `TextAsset`s. |
| **Modified** | `Assets/_Game/UI/ShopScreen.uxml` · `Assets/_Game/UI/ShopScreen.uss` · `Scripts/Presentation/Views/ShopScreenView.cs` · `Scripts/Presentation/ViewModels/ShopViewModel.cs` · `Scripts/Presentation/Flow/ShopFlowState.cs` · `Scripts/Presentation/UIRootController.cs` · `Scripts/Presentation/Store/ICharacterPurchaseFlow.cs` + `NullCharacterPurchaseFlow.cs` (Spec B step 13) · `Data/Gear/GearLine_{ringlight,mic,phone}.asset` (append one tier ref each) · the three `Platform_*.asset` (author `_signatureGearLineIds`) |
| **Created (code)** | `Scripts/Presentation/Store/PurchaseFlowStatus.cs` · `Scripts/Presentation/Store/RestoreOutcome.cs` · `Scripts/Presentation/ViewModels/StoreTab.cs` (enum) · `Scripts/Presentation/ViewModels/CharactersTabViewModel.cs` (+ `CharacterCardVM`) · `Scripts/Presentation/Views/CharactersTabView.cs` |
| **Created (data)** | `Assets/_Game/Data/Gear/ringlight_t3.asset` · `mic_t3.asset` · `phone_t3.asset` |
| **Unchanged — load-bearing** | `Scripts/Presentation/Views/BillsSectionView.cs` (**zero edits** — the "Bills survives" proof) · `Data/PropSlotSO.cs` and every `PropSlot_*.asset` · `Data/RoomLayout.asset` · `Room/RoomDioramaView.cs` · all of `Game.Core` |

**`Game.Core` gets zero new files and zero edits in this spec.** The Store is entirely Presentation + Data.

### 2.3 UXML shape

```
shop-root
├─ scrim                              (unchanged; PickingMode.Ignore in tab mode)
├─ shop-sheet                         (unchanged geometry: top 84, bottom 380)
│  ├─ store-tabs                      NEW  flex-direction: row
│  │   ├─ Button store-tab-gear       label "GEAR"
│  │   ├─ Button store-tab-characters label "CHARACTERS"
│  │   └─ Button store-tab-bills      label "BILLS"
│  ├─ store-panel-gear                NEW
│  │   ├─ Label store-legend-gear     "Paid with in-game cash you earn from posts."
│  │   ├─ ScrollView shop-lines       class store-tab__scroll   (SAME NAME as shipped)
│  │   └─ Label shop-screen__footer   "New gear only affects posts you make from now on."  (moved, verbatim)
│  ├─ store-panel-characters          NEW
│  │   ├─ Label store-legend-chars    "Paid with real money. Cosmetic only — never changes your posts."
│  │   ├─ ScrollView character-cards  class store-tab__scroll
│  │   └─ (the Restore button is the LAST child INSIDE character-cards' content container)
│  └─ store-panel-bills               NEW
│      └─ ScrollView bills-scroll     class store-tab__scroll
│          └─ bills-section           ← the shipped block, MOVED VERBATIM
│              ├─ Label "BILLS"       (unchanged)
│              ├─ bills-next-row / bills-next-icon / bills-next-label
│              ├─ bills-arrears-row / bills-arrears-label / bills-pay-button / bills-pay-label
│              ├─ bills-history-header
│              └─ bills-history
└─ close-button                       (unchanged; hidden in tab mode)
```

**Bills carry-over rule (binding).** The `bills-section` subtree is moved **as a whole, with every element name, class and child order byte-identical**. `BillsSectionView` resolves by `root.Q<…>("name")` off `shopRoot`; moving a subtree within the same document does not change any query result. Therefore `BillsSectionView.cs`, `UIRootController.RefreshBillsSection()`, `OnBillsPayClicked`, `BillCopyLibrary` and every bill event subscription are **not edited**. The *only* Bills-related change in the whole spec is one USS declaration: `.bills-section { border-bottom-width: 0; }` (the hairline separated Bills from the gear list; in a tab it is an orphan rule under the last row).

### 2.4 The nested-ScrollView trap (Unity 6000.5)

Three rules, all mandatory:

1. **Exactly one `ScrollView` per panel, never nested.** Panels are siblings, not descendants of each other.
2. The shipped rule `.shop-screen__scroll .unity-scroll-view__content-container { … }` is **replaced** by `.store-tab__scroll .unity-scroll-view__content-container { padding-bottom: var(--space-20); }` — still a **descendant** selector (a `>` chain does not match this Unity version; see the shipped comment at `ShopScreen.uss:27-31`). One rule now correctly styles all three.
3. Panels toggle with `display: none / flex`, never `visibility`. A `display: none` panel contributes no layout, so a hidden ScrollView cannot steal a wheel/drag from the visible one.

### 2.5 Tab state, persistence, navigation

| Question | Answer |
|---|---|
| Where does the selected tab live? | `UIRootController._lastStoreTab` (`StoreTab`, session-scoped field). **Not a save key** — a UI tab is not save-worthy and the v7 schema stays exactly as Spec B §6 authored it. |
| Default | `StoreTab.Gear`. |
| On `ShopFlowState.Enter` | If `Facade.Bills.Arrears > 0` → select `Bills` (see below). Otherwise select `_lastStoreTab`. |
| On tab tap | `_lastStoreTab = tab`, panel display swap. No rebuild, no VM churn. |
| On leaving the Store | `_lastStoreTab` persists for the app session; a fresh launch / new game starts on Gear. |
| Scroll offset | Gear and Characters panels are rebuilt on every `Bind` (shipped `BuildRows()` behaviour), so their scroll resets to top — unchanged from today. The Bills panel is never rebuilt, so its scroll offset persists within a session. |
| Back navigation | Unchanged. The Store is a persistent nav tab: you leave via the nav band. `ShopScreenView.BackClicked → GoToTab(AppTab.Home)` stays wired for the non-tab-mode path (`ShopScreenView.cs:53-58`). **No device-back handling is added** — none exists in this project today, and adding it here would be scope creep. |

**Arrears auto-select — the one behaviour change, and why it is required.** Today the Bills block is *always on screen* the moment you open the Shop. Tabbing it hides it; a player in arrears could stop seeing their debt entirely. Two compensations: (a) `store-tab-bills` gains a `store-tab--alert` class whenever `arrears > 0` (an accent-coloured dot after the label — USS only, no new art); (b) entering the Store with `arrears > 0` selects the Bills tab regardless of `_lastStoreTab`. It self-clears the moment they pay. Flagged **F-C5**.

---

## 3. Gear tab

### 3.1 Signature ordering — consuming `PlatformSO._signatureGearLineIds` (Spec A §6)

`UIRootController.BuildShopViewModel()` resolves the active platform (`_bootstrap.PlatformCatalogAsset` + `Facade.State.PlatformId`, exactly the Spec A resolution) and passes `platform?.SignatureGearLineIds` into an **appended-optional** ctor parameter:

```csharp
public ShopViewModel(IReadOnlyList<ShopLineSource> lines, GearService gear, Wallet wallet,
                     IReadOnlyList<string> signatureLineIds = null);   // appended-optional
public sealed class ShopLineVM { …; public bool IsSignature { get; } }
```

Ordering algorithm — **a permutation, never a filter**:

```
ordered = []
seen    = {}
foreach id in signatureLineIds ?? []:            # authored order preserved
    if catalog has a line with this id AND id not in seen:
        ordered.append(line); seen.add(id)       # unresolvable ids are INERT (S9 house rule)
foreach line in catalogLines:                    # authored catalog order preserved
    if line.Id not in seen: ordered.append(line)
assert ordered.Count == catalogLines.Count       # pinned by test 1
```

`IsSignature` is true exactly for the ids that matched. Presentation adds `shop-line--signature` to the line container and appends a small `SIGNATURE` badge to the line header, tinted with `PlatformSO._accentColor`. **No line is dimmed, collapsed, hidden, or gated.** Spec A §6's constraint is satisfied structurally: the only operation performed is a reorder of a list whose length is asserted equal to the catalog's.

**Authored values** (all resolve in `GearCatalog.asset`; pinned by Spec A test 15):

| Platform | `_signatureGearLineIds` | Reading |
|---|---|---|
| `platform_photo` | `["ringlight", "phone"]` | the plan's "IG lighting/lens" — **already shipped as two lines** |
| `platform_video` | `["phone", "mic", "pc"]` | the plan's "YouTuber camera/lens" plus audio and edit |
| `platform_live` | `["mic", "pc"]` | broadcast chain + the rig that makes a 5-tick livestream survivable (Spec A §5) |

### 3.2 Row states — "an unavailable thing must show why"

`ShopRowState` keeps all four members verbatim. Three of the four already answer *why*; one does not, and that is the gap this spec closes.

| State | State column (top) | State column (bottom) — **NEW** | Effect column |
|---|---|---|---|
| `Owned` | `OWNED` | — | `EffectText` |
| `Affordable` | `$1,440` | — | `EffectText` |
| `Insufficient` | `$1,440` (dimmed) | **`NEED $1,140 MORE`** ← new | `EffectText` |
| `Locked` | `$1,440` (dimmed) | — | `LockHint` = `"Needs Studio Softbox Ring"` (shipped) |

New VM member: `public string ShortfallText { get; internal set; }` on `ShopRowVM`, set alongside `State` to `"NEED $" + NumberFormatter.FormatExact(Cost - cash) + " MORE"` when `Insufficient`, else `""`.

**⚠ The change-detection trap — this is where the feature ships broken if the implementer is not warned.** `RecomputeStates` currently sets `changed = true` only when a row's `State` *value* differs (`ShopViewModel.cs:202-207`). Cash moving $100 → $200 against a $1,440 item leaves `State == Insufficient` on both sides, so `StatesChanged` never fires and the shortfall label freezes at the stale figure. Required predicate:

```
next     = ResolveState(...)
nextShort = (next == Insufficient) ? BuildShortfall(row.Cost, cash) : ""
if (next != row.State || nextShort != row.ShortfallText) { row.State = next; row.ShortfallText = nextShort; changed = true; }
```

**View shape.** `BuildRow` wraps the existing `.shop-row__state` Label in a new `VisualElement` `.shop-row__state-col` (`flex-direction: column; align-items: flex-end`) holding the price Label plus a new `.shop-row__shortfall` Label. `ApplyRowState`'s existing `rowEl.Q<Label>(className: "shop-row__state")` lookups still resolve (UQuery is a descendant search). The 260 px row already seats two lines in the effect column, so it seats two in the state column.

---

## 4. Gear catalog expansion

> ✅ **PLAN DEVIATION — APPROVED BY THE HUMAN, 2026-08-26.**
> The plan text asks for "per-platform signature **lines**". This section ships **three
> tier-3 items on three existing lines** instead. The architect's reasoning is in §4.1; the
> orchestrator independently verified all four factual walls against the shipped source
> (`GearEffects.cs`, `CreationConfig.cs`, the four `*_t2.asset` files) and found the analysis
> correct; the human ruled **"APPROVED as specced — three T3 items, prices as authored.
> Build the gated steps."** Steps 13–15 are no longer gated.
>
> ✅ **F-C1 — APPROVED, NARROWED.** Human ruling: *"un-reserve the Engagement **CAP** for
> `mic_t3` only (+2 E cap); Engagement **baselines** remain reserved for the future staff
> line. Update SPEC-content-gear §12 accordingly, one test value."* Applied throughout this
> section — see the ⬆ markers. The narrowing is deliberate and load-bearing: a cap says *how
> many points you may spend on Engagement*, which is earned by allocation; a baseline would
> hand Engagement score out for free, which is what the staff line is for. Every consequence
> was recomputed by the orchestrator, not carried over.

### 4.1 The finding, stated first: the plan's three new *lines* cannot be built, and should not be

I read the plan's "per-platform signature lines" against the shipped effect model. Four independent walls:

1. **Every allocatable cap is already at `MaxCategoryCap = 8` with the shipped T2 kit.** Creativity: `pc_t2 +2 → 8`. Visuals: `phone_t2 +1` + `ringlight_t2 +1` = `+2 → 8`. Production: `mic_t2 +2 → 8`. **Any new `_capBonus` on C/V/P is dead data for a kitted player** (`CreationConfig.CapFor` clamps at 8 and `EffortYield` saturates at index 8).
2. **`_stageTickReduction` is dead.** `AggregateEffort` takes the **MAX across lines, never the sum**, then clamps to 2 — and `pc_t2` already grants 2. A new speed item is either duplicate or inert. (`GearEffects.cs:82-85` — the shipped comment says this was anticipated.)
3. **Engagement is reserved by a shipped, ratified decision.** SPEC-content-gear §11 lever 3 and §12: "gear that touches Engagement (**reserved**)". This is not a stylistic preference — it is the axis identity ("the category that only knowing your audience buys").
   ⬆ **AMENDED at the gate (F-C1 approved, narrowed).** The reservation now splits: the Engagement **cap** is un-reserved for **`mic_t3` only** (+2, so `E` reaches 8); Engagement **baselines** stay fully reserved for the future staff/mastery line, on every line and every tier. `SPEC-content-gear.md` §11 lever 3 and §12 are amended to match. This wall therefore still stands for baselines — which is where the axis identity actually lives — and is lifted by exactly one authored field for caps.
4. **Effort points are budget-bounded to +2 across the whole expansion.** Coherence invariant (`BudgetCapCoherence_AllKits`, SPEC-content-gear test 7): `Σ CapFor ≥ EffortBudget` for every kit. `Σ CapFor` maxes at `8+8+8+6 = 30` and cannot rise (wall 1 + wall 3). *(⬆ **Post-gate:** F-C1 raises this to **32** via `mic_t3`'s Engagement cap. The `Σ bonusPoints = 9` bound below is **deliberately NOT re-derived against 32** — it was set by a design choice about how full a budget should feel, not by available headroom, and loosening it here would quietly undo wall 4. See §4.4.)* `EffortBudget(mastery 3) = 15 + Σ bonusPoints`, currently `15 + 7 = 22`. The design claim SPEC-content-gear §3 sells — "you can nearly fill three categories, **never all four**" (73 % fill) — degrades to 87 % at `Σ bonus = 11`. Holding fill at **80 %** caps `Σ bonusPoints` at **9**, i.e. **+2 points for the entire expansion, ever.**

Consequence: **the remaining gear design space, in total, is `+0.5 Visuals baseline`, `+1.3 Production baseline`, `+1.8 Creativity baseline` (the last on `pc`'s axis only) and `+2 effort points`.** Three new *lines* would have to divide that between them, each arriving with a stock prop, two tier props, two shop icons, a new `PropSlotSO`, a `RoomLayout` anchor and a new `_roomSlotId` that must not collide with the 19 shipped slots — **15 sprites and 3 room-layout authoring passes to distribute effects too small to fill four crisp existing line identities.** That is a worse outcome than a smaller catalog. **Rejected.**

**And the sharpest consequence, which the human must see:** `livestream`'s heaviest weight is **Engagement at 300‰** (Spec A §4.1) — the one axis gear may never touch. *A "streamer capture rig" that helps a streamer's signature format is not buildable under the current rules.* See **F-C1**.

### 4.2 What ships instead: three tier-3 items on three existing lines

This is not a fallback; it is the pre-registered fix to a shipped, human-flagged problem. SPEC-money-gear §3.E **F1**: "the gear catalog is an early/mid-game sink only… Past ~10K followers, every item is 1–2 posts of income and cash has no sink. Recommended resolution: … a future **Tier 3** / staff plan adds sinks." Tier 3 also costs **6 sprites, zero `PropSlotSO`, zero `RoomLayout` edits, zero slot-id collision risk** — `RoomSlotPlacement.Resolve(ownedTier, slot.TierSprites.Length, …)` is already generic in tier count, and `GearCatalogSO.OnValidate` already accepts contiguous `1..n`.

| Plan's ask | Ships as | Line identity preserved |
|---|---|---|
| IG lighting/lens | **`ringlight_t3` — Studio Strobe Kit** | ring light = *headroom + polish on Visuals* |
| YouTuber camera/lens tiers | **`phone_t3` — Mirrorless + Prime Lens** | phone = *a bit of everything visual, and effort* |
| streamer capture rig | **`mic_t3` — Broadcast Console + Capture Rig** | mic = *the same for Production, plus effort* (⚠ compromise — F-C1) |
| — | **`pc` gets no T3, deliberately** | pc = *effort and your afternoon back* — and its afternoon lever is already maxed (wall 2). See **F-C3**. |

### 4.3 Authored field values (shipped idiom, exact)

Every field below is inside its shipped `[Range]` and `≥` its tier-2 counterpart (`GearCatalogSO.CheckMonotonic`, all ten plan-path fields).

| Field | `ringlight_t3` | `mic_t3` | `phone_t3` |
|---|---|---|---|
| `_id` | `ringlight_t3` | `mic_t3` | `phone_t3` |
| `_lineId` | `ringlight` | `mic` | `phone` |
| `_tier` | `3` | `3` | `3` |
| `_displayName` | `Studio Strobe Kit` | `Broadcast Console` | `Mirrorless + Prime Lens` |
| `_description` | `Shape the light instead of just adding it.` | `Every take sounds like a studio.` | `Glass, not software. Real depth in every frame.` |
| `_cost` | **`1440`** | **`1800`** | **`2160`** |
| `_axis` | `1` (Visuals) — **= t2** | `0` (Creativity) — **= t2** | `1` (Visuals) — **= t2** |
| `_baselineBonus` | `0.8` — **= t2** | `0.8` — **= t2** | `1.6` — **= t2** |
| `_varianceDelta` | `-1.3` — **= t2** | `-1.3` — **= t2** | `0` — **= t2** |
| `_bonusPoints` | `1` (= t2, +0) | **`3`** (t2 = 2, **+1**) | **`3`** (t2 = 2, **+1**) |
| `_capBonusCreativity` | `0` | `0` | `0` |
| `_capBonusVisuals` | `1` (= t2) | `0` | `1` (= t2) |
| `_capBonusProduction` | `0` | `2` (= t2) | `0` |
| `_capBonusEngagement` | `0` | **`2`** ⬆ (t2 = 0, **+2** — the F-C1 grant, this asset only) | `0` |
| `_baselineCreativity` | `0` | `0` | `0` |
| `_baselineVisuals` | **`1.6`** (t2 = 1.1, **+0.5**) | `0` | `0.9` (= t2, +0) |
| `_baselineProduction` | `0` | **`1.5`** (t2 = 0.9, **+0.6**) | **`1.0`** (t2 = 0.3, **+0.7**) |
| `_baselineEngagement` | `0` | `0` | `0` |
| `_stageTickReduction` | `0` (= t2) | `0` (= t2) | `0` (= t2) |
| `_shopIcon` | `spr_icon_ringlight_t3` | `spr_icon_mic_t3` | `spr_icon_phone_t3` |
| `_roomPropSpriteId` | `prop_ringlight_t3` | `prop_mic_t3` | `prop_phone_t3` |
| `_roomPropSprite` | `spr_prop_ringlight_t3` | `spr_prop_mic_t3` | `spr_prop_phone_t3` |
| `_roomPropAnchorRoomPx` | leave `{0,0}` — **field is DEAD** (`GearSO.cs:45-47`) | idem | idem |

**Why the legacy fields (`_axis`/`_baselineBonus`/`_varianceDelta`) are copied verbatim from T2.** `GearEffects.Aggregate` (the legacy triangular path, still reachable via `SimulationFacade.TryPublishPost(string)` at `SimulationFacade.cs:341`) uses highest-owned-tier-per-line. Setting T3's legacy triple equal to T2's makes the legacy path **bit-identical whether the player owns T2 or T3**, which is the cheapest possible preservation of SPEC-content-gear test 12 (`LegacyPath_BitIdenticalWithNewGearFields`). There is no monotonic rule on these three fields, so equality is legal.

**Dead-data audit of what is *not* authored:** no T3 raises a **C/V/P** cap (all already 8 — wall 1); no T3 grants `_stageTickReduction` (wall 2); **no T3 touches an Engagement *baseline*** (wall 3 as amended — the reserve that matters); `Σ bonusPoints` lands at exactly **9** (wall 4).

**The one authored exception, and why it is not dead data:** `mic_t3._capBonusEngagement = 2` raises `CapFor(Engagement)` from 6 to **8** — the only cap in the game that was not already at the ceiling, which is precisely why it was the only lever left. It is live, not dead: `EffortYield[8] = 7.2` vs `EffortYield[6] = 6.6`, so a streamer who owns `mic_t3` can put **8** points into `livestream`'s heaviest axis (E, 300‰) instead of 6, worth `+0.6` yield ⇒ **+1 category score** in the common rounding case ⇒ `+300‰` ⇒ **+0.9 on `S`** — on the one format that no other gear in the catalog can help. That is the streamer gear identity F-C1 was raised to create.

### 4.4 Aggregate check — the coherence invariant still holds

| Kit | `Σ BonusPoints` | Budget @ mastery 0 / 3 | Caps C / *F* / V / P / E | `Σ` allocatable caps | Fill @ mastery 3 |
|---|---|---|---|---|---|
| Stock | 0 | 12 / 15 | 6 / *0* / 6 / 6 / 6 | 24 | 62 % |
| All T2 (shipped max) | 7 | 19 / **22** | 8 / *0* / 8 / 8 / 6 | 30 | 73 % |
| **All T3 + `pc_t2` (new max)** | `1+3+3+2 =` **9** | **21 / 24** | 8 / *0* / 8 / 8 / **8** ⬆ | **32** ⬆ | **75 %** ✓ |

`24 ≤ 32` ✓ — `BudgetCapCoherence_AllKits` still passes, and its sweep grows from `3⁴ = 81` combinations to `4³ × 3 = 192`. **The implementer must widen that sweep** (see step 14).

⬆ **F-C1 recomputed (orchestrator, at the gate).** `mic_t3`'s +2 Engagement cap takes `Σ` allocatable caps from 30 to **32**, so cap fill at mastery 3 **drops from 80 % to 75 %** — *closer* to the shipped 73 %, not further from it. This is the "relaxes the invariant rather than straining it" claim in F-C1, now arithmetic rather than assertion: the headroom grew while the budget did not. SPEC-content-gear §3's design claim is unaffected and arguably sharpened — with budget 24 against caps `8/8/8/8`, a player can fill **exactly three categories to the brim and put nothing in the fourth**, which is the literal statement of "nearly fill three, never all four". `Σ bonusPoints` stays at **9**; the +2 cap does **not** license a 10th point (the 80 %-fill ceiling that bounded it was a design choice about budget, not about headroom, and re-deriving it against 32 would silently loosen wall 4).

Maxed baselines after the expansion: **C 0.7** (unchanged) · **V `1.6 + 0.9 = 2.5`** · **P `1.5 + 1.0 = 2.5`** — both land exactly on SPEC-content-gear §11 lever 2's advisory ceiling ("raising these past ~2.5 per category starts clipping against the 1..10 clamp and buys nothing"), neither past it.

### 4.5 Cost/benefit — worked against the live economy

**Late-game fixture L (state exactly in tests).** `F = 10000` ⇒ `r = 0.40·10000 + 1.00·(40 + 22·√10000) = 4000 + 40 + 2200 = ` **6240** (pinned in `LikeCurveTests`). `rate = 60000 + floor(90000·10000/14000) = 60000 + 64285 = ` **124285** µ$/like. `TopicDef("t", audienceScale 1.00, freshnessResistance 1.00)`, no recent history ⇒ **Freshness 10**, neutral affinity **1000‰**, mastery tier **0**, budget Scrappy, `x = 1.0` (`u5 = 0.5`), no trend / boost / hype. Baseline kit = **all T2** (`bonus 7 ⇒ budget 19`, caps `8/–/8/8/6`, baselines `C 0.7 / V 2.0 / P 1.2`).

---

**W1 — `ringlight_t3` on `photoset`** (weights `C200 V300 P100 E150` + `F250`; bias `C 0 / V +0.6 / P −0.4 / E −0.2`).
Jitter: `u_C = u_P = u_E = 0.5` (term 0), **`u_V = 0.7`** (term `+0.2`). Allocation **C6 V4 P4 E5 = 19** (caps 8/8/8/6 ✓). Yields `[6]=6.6, [4]=5.2, [4]=5.2, [5]=6.0`.

*Before (all T2):*
`C = round(1.0 + 6.6 + 0.0 + 0.7 + 0) = round(8.3) = 8` · `V = round(1.0 + 5.2 + 0.6 + 2.0 + 0.2) = round(9.0) = 9` · `P = round(1.0 + 5.2 − 0.4 + 1.2) = round(7.0) = 7` · `E = round(1.0 + 6.0 − 0.2 + 0) = round(6.8) = 7` · `F = 10`.
`Σ‰ = 200·8 + 250·10 + 300·9 + 100·7 + 150·7 = 1600 + 2500 + 2700 + 700 + 1050 = ` **8550**.
`S = round(3.0·8550/1000) = round(25.65) = ` **26**. `m = 0.20 + 0.002·676 = ` **1.552**.
`total = round(1.552 · 6240 · 1.0) = round(9684.48) = ` **9684 likes**.
`cash = floor(9684 · 124285 / 10⁶) = floor(1,203,575,940/10⁶) = ` **$1203** (carry 575 940 µ$).

*After (+`ringlight_t3`: V baseline 2.0 → 2.5), identical allocation, identical jitter:*
`V = round(1.0 + 5.2 + 0.6 + 2.5 + 0.2) = round(9.5) = ` **10** (round **half away** from zero).
`Σ‰ = 1600 + 2500 + 3000 + 700 + 1050 = ` **8850** · `S = round(26.55) = ` **27** · `m = 0.20 + 0.002·729 = ` **1.658**.
`total = round(1.658 · 6240) = round(10345.92) = ` **10346 likes** · `cash = floor(10346 · 124285/10⁶) = floor(1,285,852,610/10⁶) = ` **$1285**.

> **Δ = +662 likes, +$82 per post. Payback of $1,440 = 17.6 ⇒ 18 posts.**

---

**W2 — `mic_t3` on `livestream`** (weights `C175 V100 P175 E300` + `F250`; bias `C 0 / V −0.4 / P −0.2 / E +0.6`). All four jitters `u = 0.5` (term 0).

*Before (all T2, budget 19):* allocation **C5 V3 P5 E6 = 19** (E at its cap 6 ✓). Yields `6.0, 4.2, 6.0, 6.6`.
`C = round(1+6.0+0+0.7) = round(7.7) = 8` · `V = round(1+4.2−0.4+2.0) = round(6.8) = 7` · `P = round(1+6.0−0.2+1.2) = round(8.0) = 8` · `E = round(1+6.6+0.6+0) = round(8.2) = 8` · `F = 10`.
`Σ‰ = 175·8 + 250·10 + 100·7 + 175·8 + 300·8 = 1400 + 2500 + 700 + 1400 + 2400 = ` **8400** · `S = round(25.2) = ` **25** · `m = 0.20+0.002·625 = ` **1.450**.
`total = round(1.450 · 6240) = ` **9048 likes** · `cash = floor(9048·124285/10⁶) = floor(1,124,530,680/10⁶) = ` **$1124**.

*After (+`mic_t3`: P baseline 1.2 → 1.8, bonus 7 → 8 ⇒ budget **20**, **and E cap 6 → 8** ⬆):*
⬆ **Recomputed at the gate.** As originally authored, the extra point went to P *because E was capped at 6*. F-C1 removes exactly that constraint, so the streamer now takes the route the ruling was made to open: the point goes into **Engagement**, `livestream`'s heaviest axis at 300‰.
Allocation **C5 V3 P5 E7 = 20** (E 7 ≤ its new cap 8 ✓). Yield `[7] = 7.0`.
`E = round(1 + 7.0 + 0.6 + 0) = round(8.6) = ` **9**; C/V/P/F unchanged.
`Σ‰ = 175·8 + 250·10 + 100·7 + 175·8 + 300·9 = 1400 + 2500 + 700 + 1400 + 2700 = ` **8700** · `S = round(26.1) = ` **26** · `m = ` **1.552** · `total = ` **9684 likes** · `cash = ` **$1203**.

> **Δ = +636 likes, +$79 per post. Payback of $1,800 = 22.8 ⇒ 23 posts.**

**Honest note on what F-C1 did and did not change here.** The outcome tuple is *identical* to the pre-F-C1 version — `(25, 9048, $1124) → (26, 9684, $1203)` either way — because the E route (8700‰) and the old P route (8575‰) both round to `S = 26`. **At this budget F-C1 buys reachability, not score.** Its payoff arrives at higher budgets: at mastery 3 the budget is 24, and the old `E` cap of 6 hard-stopped a streamer at 6 points on their 300‰ axis no matter how much budget they had. The cap is the constraint that used to bind, and now doesn't. Anyone re-tuning this should not read the unchanged tuple as "F-C1 did nothing".

---

**W3 — `phone_t3` on `documentary`** (weights `C200 V200 P250 E100` + `F250`; bias `C −0.3 / V +0.3 / P +0.6 / E −0.6`). All four jitters `u = 0.5`.

*Before (all T2, budget 19):* allocation **C4 V4 P6 E5 = 19**. Yields `5.2, 5.2, 6.6, 6.0`.
`C = round(1+5.2−0.3+0.7) = round(6.6) = 7` · `V = round(1+5.2+0.3+2.0) = round(8.5) = 9` (half away) · `P = round(1+6.6+0.6+1.2) = round(9.4) = 9` · `E = round(1+6.0−0.6+0) = round(6.4) = 6` · `F = 10`.
`Σ‰ = 200·7 + 250·10 + 200·9 + 250·9 + 100·6 = 1400 + 2500 + 1800 + 2250 + 600 = ` **8550** · `S = ` **26** · `m = ` **1.552** · `total = ` **9684** · `cash = ` **$1203**.

*After (+`phone_t3`: P baseline 1.2 → 1.9, bonus 7 → 8 ⇒ budget **20**):* the new point goes to E (P would clamp). Allocation **C4 V4 P6 E6 = 20**. Yield `[6] = 6.6`.
`P = round(1 + 6.6 + 0.6 + 1.9) = round(10.1) = ` **10** · `E = round(1 + 6.6 − 0.6 + 0) = round(7.0) = ` **7**; C/V/F unchanged.
`Σ‰ = 1400 + 2500 + 1800 + 2500 + 700 = ` **8900** · `S = round(26.7) = ` **27** · `m = ` **1.658** · `total = ` **10346** · `cash = ` **$1285**.

> **Δ = +662 likes, +$82 per post. Payback of $2,160 = 26.3 ⇒ 27 posts.**

### 4.6 Pricing: why 3 × T2, and the honest diminishing-returns disclosure

The shipped ladder is exactly `T2 = 4 × T1` (120→480, 150→600, 180→720, 210→840). T3 ships at **3 × T2** — a deliberate step *down* in ratio, because the T1→T2 step bought baseline **and** points **and** cap headroom, while T2→T3 can only buy baseline plus (twice) a single point.

**Pacing check against SPEC-money-gear §3.D's two wall rules.** The greedy schedule completes the T2 kit at **post 35, F ≈ 3,500, balance $211** (§3.C). At `F = 3500`: `r = 1400 + 40 + 22·59.161 = 2741.6`; with the full T2 kit `S ≈ 24 ⇒ m = 1.352 ⇒ ≈ 3706 likes`; `rate = 60000 + floor(90000·3500/7500) = 102000` ⇒ **≈ $378/post**, rising.

| # | Item | Cost | Cost in posts *at the moment it becomes the target* | Bought ≈ post | Gap |
|---|---|---|---|---|---|
| 9 | `ringlight_t3` | $1,440 | 1440 / 378 = **3.8** | 39 | 4 |
| 10 | `mic_t3` | $1,800 | 1800 / ~420 = **4.3** | 44 | 5 |
| 11 | `phone_t3` | $2,160 | 2160 / ~470 = **4.6** | 49 | 5 |

Max gap **5** (rule: < 8 ✓). Worst single-item ratio **4.6 posts** (rule: ≤ 10 ✓). Total new sink **$5,400** — against a shipped catalog total of $3,300, i.e. it **2.6×'s** the game's entire cash sink, which is exactly the F1 problem it was pre-registered to solve.

**The disclosure the human must see (F-C2).** Score bought per dollar, on the `ringlight` line, expectation-based (jitter is uniform of width 1, so `E[round(raw + j)] = raw` exactly, hence `E[Δscore] = Δbaseline` exactly; `ΔS = 3.0 · w · Δbaseline / 1000`):

| Purchase | Marginal | `E[ΔS]` on `photoset` (`w_V` 300) | Cost | **S per $100** |
|---|---|---|---|---|
| `ringlight_t1` | cap V +1, V baseline +0.5 | ≈ 0.45 | $120 | **0.375** |
| `ringlight_t2` | V baseline +0.6, +1 point | ≈ 1.08 | $480 | **0.225** |
| `ringlight_t3` | V baseline +0.5 | ≈ 0.45 | $1,440 | **0.031** |

T3 buys **~7× less score per dollar than T2**. That is a real cliff, and it is *partly* the intended shape — SPEC-money-gear §4.2 point 3: "the clamp already *is* the diminishing-returns device… tier 2 buys less per dollar than tier 1 — exactly the tycoon shape, for free." But 7× is steeper than the 1.7× T1→T2 step. Two mitigations, both true: measured in **posts** (the metric §3.D actually uses) T3 costs *less* than T2 did, because income has grown 4–6× by then; and T3's second job is the room diorama's top-tier prop, which is a payoff the ROI table cannot price. **Lever if the human disagrees:** halve to `$720 / $900 / $1,080` — lands at 0.063 S/$100, a 3.6× step, still diminishing, and the schedule tightens to ~2 posts per item. One `_cost` field each; no other number in this spec moves.

---

## 5. Characters tab

### 5.1 What it consumes (no parallel model)

Exactly Spec B's types: `CharacterCatalogSO` (six entries, catalog order), `CharacterSO` (`_id, _displayName, _platform, _personalityBlurb, _portrait, _selectCardArt, _accentColor, _priceTier, _storeProductId`), `Game.Core.Store.CharacterAvailability { Free, Owned, Locked }`, `EntitlementRules.Resolve(bool isFreeTier, string productId, IEntitlementStore store)`, `IEntitlementStore`, `Game.Presentation.Store.ICharacterPurchaseFlow`. **No new availability model, no new entitlement store, no `CharacterDef` in Core.**

### 5.2 The `ICharacterPurchaseFlow` extension (append-only)

Spec B §7.1's five members keep their **exact signatures and semantics**. Stage 5 needs five more to be a fill-in rather than a redesign — each maps 1:1 onto something the `implement-in-app-purchases` skill's workflow produces:

```csharp
namespace Game.Presentation.Store {
  public enum PurchaseFlowStatus { Uninitialised = 0, Connecting = 1, Ready = 2, Unavailable = 3 }

  public readonly struct RestoreOutcome {
      public enum Kind { Restored = 0, NothingToRestore = 1, Failed = 2 }
      public readonly Kind Result; public readonly int Count; public readonly string Reason;
      public static RestoreOutcome Restored(int count);
      public static RestoreOutcome Nothing();
      public static RestoreOutcome Failed(string reason);
  }

  public interface ICharacterPurchaseFlow {
      // --- Spec B §7.1, verbatim ---
      bool IsAvailable { get; }                       // == (Status == Ready)
      void Begin(string characterId);
      event Action<string> Purchased;                 // characterId
      event Action<string, string> Failed;            // characterId, reason
      void RestorePurchases();
      // --- APPENDED for Stage 5 ---
      PurchaseFlowStatus Status { get; }              // Connect()/OnStoreConnected/OnStoreDisconnected
      bool IsPending(string characterId);             // PurchaseProduct issued, no OnPurchasePending yet
      event Action<string> Deferred;                  // OnPurchaseDeferred (Ask-to-Buy) — NEVER grants
      event Action<RestoreOutcome> RestoreCompleted;  // RestoreTransactions callback
      bool TryGetLocalizedPrice(string characterId, out string price);  // from the fetched Product
  }
}
```

Mapping to the skill's workflow, so Stage 5 has nothing to invent: `Status` ← `Connect()` / `OnStoreConnected` / `OnStoreDisconnected` (**not** `OnStoreConnectionFailed`, which does not exist in v5) · `TryGetLocalizedPrice` ← `FetchProducts` → `OnProductsFetched` (false while `OnProductsFetchFailed` is the last outcome — **prices are never authored in a `CharacterSO`**) · `Begin` ← `PurchaseProduct(product)` · `Purchased` ← `OnPurchasePending` → grant → **`ConfirmPurchase(pendingOrder)`** → `OnPurchaseConfirmed` · `Failed` ← `OnPurchaseFailed` / `FailedOrder.FailureReason` + `.Details` · `Deferred` ← `OnPurchaseDeferred` · `RestoreCompleted` ← `RestoreTransactions(callback)`, whose re-deliveries arrive as further `Purchased` events · non-consumable products only, three of them.

`NullCharacterPurchaseFlow` (v1): `Status = Uninitialised`, `IsAvailable = false`, `IsPending = false`, `TryGetLocalizedPrice = false`, `Begin` is a no-op, **`RestorePurchases()` raises `RestoreCompleted(RestoreOutcome.Nothing())` synchronously** — so the Restore button is fully click-testable before IAP exists.

**De-duplication (skill: "`OnPurchasePending` may fire multiple times").** `Purchased` handlers must be idempotent: the tab re-runs `EntitlementRules.Resolve` for that card and re-renders; it never increments anything. `IEntitlementStore.Grant(productId)` must be a set-insert (no-op if present) in **both** `InMemoryEntitlementStore` and `PlayerPrefsEntitlementStore`. Pinned by test 16(d).

### 5.3 Card content and the three availability states

Six cards, `CharacterCatalogSO` order, one per row (portrait phone, one hand). Each card: `_selectCardArt` (fallback `_portrait` at 96 px, fallback `spr_avatar_neutral`), `_displayName`, the platform badge (`PlatformSO._badgeIcon` + `PlatformSO._displayName` — **both authored, R1**), `_personalityBlurb`, `_accentColor` border.

| `CharacterAvailability` | Chip | Body line | CTA |
|---|---|---|---|
| **`Free`** | `FREE` (neutral token, not a sale badge) | "Playable from New Game." | none |
| **`Owned`** | `OWNED` + tick | "Choose them when you start a new game." | none |
| **`Locked`** | the localized price, or `PRICE UNAVAILABLE` | *"{FreeSiblingDisplayName} also posts on {PlatformDisplayName}."* (Spec B §7.1 / F-B3, reused verbatim) | see §5.4 |

**Free-vs-paid legibility without shaming either way.** Free cards are **not** marked "free version", "basic", or "starter", and paid cards are **not** marked "premium", "pro" or "best value". A Free card and an Owned card are visually identical except for the chip word — because they *are* identical: both are a face you can play right now. The only asymmetry is that a Locked card has a price and a CTA. The free-sibling line on every locked card is what makes the purchase legible as cosmetic; keeping it is the single most important copy decision on this tab.

**R6 — the free path never touches the store.** `EntitlementRules.Resolve` returns `Free` **before** dereferencing `store` (Spec B §3.2, pinned by its test 6's spy-store call count of 0). The Characters tab must additionally never gate *rendering* on the flow: `CharactersTabViewModel`'s constructor builds all six `CharacterCardVM`s synchronously from the catalog, and only the Locked cards' CTA state consults `ICharacterPurchaseFlow`. A `null` store and a `null` flow are both legal inputs.

### 5.4 CTA state machine (Locked cards only)

Resolved in this order; the first match wins.

| # | Condition | CTA | Reason line under the CTA |
|---|---|---|---|
| 1 | `flow.IsPending(characterId)` | disabled, label `…` | "Purchase in progress…" |
| 2 | card is in the deferred set (`Deferred` fired, no `Purchased`/`Failed` since) | disabled | "Waiting for approval." |
| 3 | `flow == null` **or** `Status == Uninitialised` | disabled | "Coming soon." ← **v1 ships here** |
| 4 | `Status == Connecting` | disabled, label `…` | "Connecting to the store…" |
| 5 | `Status == Unavailable` | disabled | "Store unavailable. Check your connection." |
| 6 | `Status == Ready` **and** `TryGetLocalizedPrice == false` | disabled | "Price unavailable right now." |
| 7 | `Status == Ready` **and** price known | **enabled**, label = the localized price | — |

Tap on an enabled CTA → `flow.Begin(characterId)` → row 1. `Failed(id, reason)` clears pending, re-renders, and shows a toast: "Purchase didn't go through." (never the raw `reason` — that goes to `Debug.LogWarning`, matching `ShopScreenView.cs:198-201`'s precedent). `Purchased(id)` clears pending/deferred, re-resolves that card to `Owned`, and shows a toast: "{DisplayName} unlocked."

**What a player with no network sees (R6, spelled out).** Airplane mode, cold launch, v1 or Stage 5: three Free cards render fully, look normal, and carry no spinner. Three Locked cards render fully — art, name, blurb, badge, free-sibling line — with a greyed CTA and a one-line reason. The Restore button is present and enabled. The Gear tab and the Bills tab are entirely unaffected. **Nothing on this screen ever waits on a network call to draw.**

### 5.5 Restore Purchases

**Placement:** the last child inside the Characters ScrollView's content container, below the sixth card. Not floating, not in the tab bar, not on the character-select screen (Spec B §7.1 explicitly assigns it here). Inside the ScrollView it inherits the shipped 380 px sheet inset and can never sit under the nav band or the centre `[+]` button's 258 px overhang.

**Style/copy:** full-width `btn-secondary`, label **`RESTORE PURCHASES`**; a caption below it: "Already bought someone on this Apple ID? Tap to get them back."

**Always enabled**, except while a restore is in flight. It is *not* disabled when offline: Apple requires the control to be reachable, and a greyed button teaches the player the app is broken rather than that the network is.

**Behaviour:**

1. Tap → label → `RESTORING…`, `SetEnabled(false)` → `flow.RestorePurchases()`.
2. `RestoreCompleted(outcome)` → label restored, `SetEnabled(true)`, cards re-resolved, toast:
   - `Restored(n)`, `n ≥ 1` → **"Restored {n} purchase(s)."** — restored cards flip to `Owned` on the same frame.
   - `Restored(0)` or `NothingToRestore` → **"No purchases to restore."** — plain, informational, **never a red/error treatment**. This is the single most common real outcome and must not read as a failure.
   - `Failed(reason)` → **"Couldn't reach the store. Try again."** `reason` goes to `Debug.LogWarning` only.
3. **Timeout guard, 20 s.** If no `RestoreCompleted` arrives, the view re-enables the button and shows the `Failed` copy. A store that never answers must never leave the only compliance control permanently dead. (Driven from `ShopScreenView.Tick(deltaTime)`, the shipped shake-timer precedent at `ShopScreenView.cs:204-218`.)
4. Leaving the tab or the screen mid-restore cancels the timer and re-enables the button on the next `Bind`; `RestoreCompleted` arriving while unbound is dropped harmlessly (the VM is disposed).

---

## 6. R7 — currency-separation audit

**Every purchasable surface in the Store, exhaustively:**

| # | Surface | Currency | Mechanism | Grants power? |
|---|---|---|---|---|
| 1 | Gear tab — 11 gear rows (8 shipped + 3 new T3) | **In-game cash** | `ShopViewModel.TryPurchase` → `GearService.TryPurchase` → `Wallet.TrySpend` | Yes — that is the point |
| 2 | Bills tab — `PAY $X` | **In-game cash** | `Facade.Bills.TryPayNow()` | No (clears a debt) |
| 3 | Characters tab — 3 Locked-card CTAs | **Real money** | `ICharacterPurchaseFlow.Begin` → Unity IAP non-consumable | **No** — Spec B §4's exhaustive table, every row "No" |
| 4 | Characters tab — Restore Purchases | **None** | `RestorePurchases()` | No |

**There is no fifth surface.** No currency pack, no consumable, no bundle, no discount, no "remove ads", no gear purchasable with real money, no cash purchasable with real money, and no cross-sell of any kind between tab 1 and tab 3.

**How the UI makes the wall obvious to a player** — five signals, none of them a comment:

1. **Never co-visible.** Gear and Characters are separate tabs; `display: none` means a card and a gear row are never on screen together.
2. **Two legend lines, one per panel.** Gear: *"Paid with in-game cash you earn from posts."* Characters: *"Paid with real money. Cosmetic only — never changes your posts."* Present on first paint, not behind a tap.
3. **Different price glyphs.** Gear uses `"$" + NumberFormatter.FormatExact(long)` → `$1,440` — a whole-dollar, comma-grouped in-game figure. Characters uses **only** the store's localized price string (`$4.99`, `€4,99`, `¥600`) — decimalised, possibly non-`$`. The two formats never collide, and `NumberFormatter` is never called on the Characters tab.
4. **Structural absence of the wallet.** `CharactersTabViewModel`'s constructor signature is `(IReadOnlyList<CharacterSO>, IEntitlementStore, ICharacterPurchaseFlow, PlatformCatalogSO)` — **no `Wallet`, no `GearService`, no `CreationConfig`, no `SimulationFacade`.** A designer or implementer cannot express "spend cash on a character" or "this character boosts X" because the reference does not exist in the type. Pinned by reflection test 13, the same technique Spec B §2.1 used for `CharacterSO`'s numeric fields.
5. **Copy prohibition (enforced by test 14).** No string rendered on the Characters tab may contain `faster`, `boost`, `bonus`, `+`, `unlock content`, `more followers`, `more views`, `cash`, `$` followed by a digit from `NumberFormatter`, or a gear line's display name.

---

## 7. Test cases (EditMode — 16 new; exact expected values)

**Gear ordering & state**

1. **`Store_SignatureOrderIsAPermutationNeverAFilter`** — catalog lines in authored order; `signatureLineIds = ["phone","mic"]` ⇒ `Lines.Select(l => l.LineId)` is `["phone","mic"]` followed by the remaining catalog ids **in catalog order**; `Lines.Count == GearCatalog.Lines.Count`; the two id multisets are equal. Repeat for `null`, `[]`, `["ghost"]`, and `["mic","mic","phone"]` (duplicate ignored) ⇒ in all four the count is unchanged and every catalog id appears exactly once. **The Spec A §6 "never hide a line" pin — never delete.**
2. **`Store_SignatureFlagMatchesInput`** — with `["phone","mic"]`, `IsSignature` is true for exactly `phone` and `mic`, false for `ringlight` and `pc`; with `["ghost"]`, false for all four.
3. **`Store_InsufficientRowStatesTheShortfall`** — cash `300`, `mic_t3` cost `1800`, `mic_t2` owned ⇒ `State == Insufficient` and `ShortfallText == "NEED $1,500 MORE"`. Cash `1800` ⇒ `Affordable`, `ShortfallText == ""`.
4. **`Store_ShortfallRefreshesOnCashChangeWithoutStateChange`** — cash `100` → `ShortfallText == "NEED $1,700 MORE"`; credit `+100` (state stays `Insufficient`); `StatesChanged` **fires exactly once** and `ShortfallText == "NEED $1,600 MORE"`. **The change-detection trap pin — never delete.**

**Gear data & balance**

5. **`GearT3_AssetsMatchSpecCGrid`** — the §4.3 table field-for-field for all three assets, including `_stageTickReduction == 0`, every `_capBonus*` equal to its T2 counterpart, every `_baselineEngagement == 0`, and `_cost` `1440 / 1800 / 2160`.
6. **`GearT3_MonotonicAndContiguous`** — each of the three lines has tiers `[1,2,3]` contiguous; every one of the ten plan-path fields at T3 is `>=` T2; `pc` still has exactly two tiers.
7. **`GearEffort_MaxedKitWithT3`** — owning `{ringlight_t3, mic_t3, phone_t3, pc_t2}` ⇒ `BonusPoints == 9`, **`CategoryCapBonus == {2,0,2,2,2}`** ⬆, **`CategoryBaselineBonus == {0.7, 0, 2.5, 2.5, 0}`** (exact doubles — **the Engagement baseline is still `0` and this assertion is the F-C1 narrowing pin: caps un-reserved, baselines NOT**), `StageTickReduction == 2`. `EffortBudget(9, masteryTier: 3) == 24`; **`Σ CapFor(allocatable) == 32`** ⬆.
8. **`BudgetCapCoherence_AllKitsWithT3`** — the shipped sweep widened from `3⁴ = 81` to **`4³ × 3 = 192`** combinations × mastery tiers 0–3: `Σ CapFor(allocatable) >= EffortBudget` in every one. **Supersedes the 81-combination sweep in SPEC-content-gear test 7.**
9. **`GearT3_NoDeadStat`** — for the maxed T3 kit: `CapFor(Creativity) == CapFor(Visuals) == CapFor(Production) == 8` **both with T3 present and with T3 absent** (proving no T3 raises a C/V/P cap — all three were already at the ceiling); **`CapFor(Engagement) == 8` with `mic_t3` owned and `== 6` without** ⬆ (the F-C1 grant, and the proof it is live rather than dead); **`CategoryBaselineBonus[Engagement] == 0.0` for every kit including the maxed one** ⬆ (the narrowing: caps only, never baselines); `AggregateEffort(["pc_t2","mic_t3"]).StageTickReduction == 2` and `AggregateEffort(["mic_t3"]).StageTickReduction == 0` (proving T3 adds no tick reduction).
10. **`GearT3_WorkedPayback_W1W2W3`** — the §4.5 fixture L. Asserts, per worked example, the tuple `(ScoreSum, TotalLikesTarget, lifetime cash)`: **W1** `photoset` `(26, 9684, 1203)` → `(27, 10346, 1285)`; **W2** `livestream` `(25, 9048, 1124)` → `(26, 9684, 1203)`; **W3** `documentary` `(26, 9684, 1203)` → `(27, 10346, 1285)`. Category vectors also pinned: W1 `(8,10,9,7,7)`→`(8,10,10,7,7)`; **W2 `(8,10,7,8,8)`→`(8,10,7,8,9)`** ⬆ *(the after-vector moved at the gate: F-C1 sends the extra point to E, not P — allocation `C5 V3 P5 E7`, `Σ‰ 8700`. The tuple is unchanged because both routes round to `S = 26`; see §4.5's honest note)*; W3 `(7,10,9,9,6)`→`(7,10,9,10,7)`.
11. **`GearT3_LegacyPathUnchangedBetweenT2AndT3`** — a golden seed published via `TryPublishPost(topicId)` owning `ringlight_t2` vs `ringlight_t3` yields **bit-identical** `Creativity/Freshness/Visuals/ScoreSum/RngFactor/TotalLikesTarget` (the copied legacy triple). Companion to SPEC-content-gear test 12.

**Characters tab**

12. **`Characters_SixCardsFromCatalogOrder`** — `CharactersTabViewModel` built from `CharacterCatalog.asset` yields six cards, ids in catalog order, availabilities `[Free, Locked, Free, Locked, Free, Locked]` with `store = null`.
13. **`Characters_TabViewModelHasNoEconomyReference`** — reflection over `CharactersTabViewModel`'s fields, constructor parameters and properties: **zero** members whose type is or contains `Wallet`, `GearService`, `SimulationFacade`, `CreationConfig`, `GearCatalogSO` or `GearSO`. **The R7 structural pin — never delete.**
14. **`Characters_CopyContainsNoPowerOrCashLanguage`** — every string a `CharacterCardVM` exposes (`ChipText`, `BodyLine`, `ReasonLine`, `CtaLabel`) plus the two legend strings and the Restore copy, lower-cased, contain none of: `faster`, `boost`, `bonus`, `unlock content`, `more followers`, `more views`, `premium`, `basic`, `starter`, `pro`, and no gear line display name. **The R7/R4 copy pin.**
15. **`Characters_OfflineAndNullStoreFullyUsable`** — `store = null`, `flow = null`: all six cards build without throwing; the three `Free` cards have `Availability == Free`, `Cta == None`; the three `Locked` cards have `CtaEnabled == false` and `ReasonLine == "Coming soon."`; the free-sibling line names the correct character for each locked card's platform; **`IEntitlementStore` is never queried** (spy store: `IsOwned` call count `== 0` for the three free ids). Repeat with `flow = NullCharacterPurchaseFlow` ⇒ identical result. **The R6 pin — never delete.**
16. **`Characters_RestoreThreeOutcomesAndIdempotentGrant`** — a fake flow: (a) `RestorePurchases()` → `RestoreCompleted(Nothing())` ⇒ toast text `"No purchases to restore."`, button re-enabled, **no card changes state**; (b) `Restored(2)` after granting `iap.char_video_2` and `iap.char_live_2` ⇒ toast `"Restored 2 purchase(s)."` and both cards read `Owned`; (c) `Failed("network")` ⇒ toast `"Couldn't reach the store. Try again."`, button re-enabled; (d) `Grant("iap.char_video_2")` twice ⇒ `IEntitlementStore.All.Count` unchanged and the card is still `Owned` (idempotency, per the skill's de-duplication rule).

---

## 8. Implementation order (each step leaves the project compiling and green)

**Precondition:** SPEC-platform-archetypes steps 1–15 and SPEC-character-roster steps 1–18 have landed. *(The §4 human sign-off was given 2026-08-26 — **no step in this list is gated any more**.)*

1. **Archive.** Byte-copy `UI/ShopScreen.uxml` → `Assets/_Game/_retired/ShopScreen.uxml.pre-store-v2.txt` and `UI/ShopScreen.uss` → `…/ShopScreen.uss.pre-store-v2.txt`; record both SHA-256 values in `STATUS.md`. *(No git — nothing is ever deleted.)*
2. `Game.Presentation.Store`: add `PurchaseFlowStatus.cs` and `RestoreOutcome.cs`; append the five members of §5.2 to `ICharacterPurchaseFlow`; implement them on `NullCharacterPurchaseFlow` (`Status = Uninitialised`; `RestorePurchases()` raises `RestoreCompleted(Nothing())` synchronously). *(Compiles; nothing consumes them yet.)*
3. Make `IEntitlementStore.Grant` idempotent in `InMemoryEntitlementStore` and `PlayerPrefsEntitlementStore`. **+ test 16(d).**
4. `ShopViewModel`: appended-optional `signatureLineIds` param + §3.1 ordering + `ShopLineVM.IsSignature`. **+ tests 1, 2.**
5. `ShopViewModel`/`ShopRowVM`: `ShortfallText` + the §3.2 change-detection predicate in `RecomputeStates` **and** `InitializeStates`. **+ tests 3, 4.**
6. New `StoreTab.cs` enum (`Gear = 0, Characters = 1, Bills = 2`); new `CharacterCardVM` + `CharactersTabViewModel.cs` per §5.3–§5.4, including the free-sibling lookup (`CharacterCatalogSO.FreeCharacterFor(platform)`), the deferred set, the pending lookup, and the localized-price fallback. **+ tests 12, 13, 14, 15, 16(a–c).**
7. `UI/ShopScreen.uxml`: the §2.3 tree. Move the `bills-section` subtree **verbatim** into `store-panel-bills`; keep `name="shop-lines"` on the gear ScrollView; keep the footer Label inside the gear panel. Verify `BillsSectionView` still resolves all eight names.
8. `UI/ShopScreen.uss`: tab-bar rules (`.store-tabs`, `.store-tab`, `.store-tab--selected`, `.store-tab--alert`); `.store-panel { display: none } .store-panel--active { display: flex }`; **replace** `.shop-screen__scroll .unity-scroll-view__content-container` with `.store-tab__scroll .unity-scroll-view__content-container` (descendant selector, §2.4); `.store-legend`; `.shop-row__state-col`, `.shop-row__shortfall`; `.character-card` block; `.restore-button` block; **`.bills-section { border-bottom-width: 0; }`** — the only Bills visual change in this spec.
9. `ShopScreenView`: tab queries, `SelectTab(StoreTab)`, `event Action<StoreTab> TabChanged`, `store-tab--alert` toggle, the `.shop-row__state-col` + shortfall label in `BuildRow`/`ApplyRowState`, the `SIGNATURE` badge on signature line headers, and `#if UNITY_EDITOR DebugForceSelectTab(StoreTab)` (the `DebugForceRowClicked` precedent).
10. New `CharactersTabView.cs`: queries `character-cards` off the same `shopRoot` (the `BillsSectionView` precedent), builds six cards programmatically (the `BuildRows` precedent), appends the Restore button as the last content child, owns the 20 s restore timer driven from `ShopScreenView.Tick`, and exposes `#if UNITY_EDITOR DebugForceCtaClicked(string characterId)` / `DebugForceRestoreClicked()`.
11. `UIRootController`: `_lastStoreTab` field; resolve the active `PlatformSO` and pass `SignatureGearLineIds` into `BuildShopViewModel()`; new `BuildCharactersTabViewModel()`; construct and wire `CharactersTabView` beside `BillsView` (line ~549); route its purchase/restore toasts through the existing `ToastView`; `SetVisible` dispatch unchanged.
12. `ShopFlowState.Enter`: bind both VMs, `RefreshBillsSection()`, then `ShopView.SelectTab(Facade.Bills.Arrears > 0 ? StoreTab.Bills : _ctrl.LastStoreTab)`, then `ShowScreen(ScreenKind.Shop)`. `Exit`: unbind both.
13. **Author gear assets:** `ringlight_t3.asset`, `mic_t3.asset`, `phone_t3.asset` per §4.3 — **including `mic_t3._capBonusEngagement = 2`, the F-C1 grant** (`_shopIcon`/`_roomPropSprite` may be **null** until §9's art lands — `_roomPropSpriteId` must still be non-empty or `GearSO.OnValidate` errors); append each to its `GearLine_*.asset._tiers` list. **+ tests 5, 6, 7, 9, 10, 11.**
14. Widen `BudgetCapCoherence_AllKits` from 81 to 192 combinations. **+ test 8.** *(This is an edit to a shipped test — it must be done in the same step as 13 or the suite goes red.)*
    ⚠️ **Also re-check this test's own bound against the new `Σ CapFor = 32`.** It asserts `Σ CapFor(allocatable) >= EffortBudget`; the margin widens from `30 − 24 = 6` to `32 − 24 = 8`, so it cannot newly fail — but if the shipped implementation hard-codes `30` anywhere rather than summing `CapFor`, that literal is now wrong. Grep for it before assuming.
14b. **Amend the shipped `SPEC-content-gear.md` for F-C1** — §11 lever 3 and §12, per the human's ruling ("update SPEC-content-gear §12 accordingly, one test value"). The Engagement **cap** is un-reserved for `mic_t3` only; Engagement **baselines** stay reserved for the future staff line. Both sections must say which half moved, so a future reader cannot mistake this for the whole reservation lapsing. **This is a documentation step with a test consequence and it must not be skipped** — leaving the shipped spec claiming Engagement is fully reserved while an asset grants an Engagement cap is exactly the kind of spec/code drift that made `ReachPercent` dead data for three plans.
15. **Author platform data:** `_signatureGearLineIds` on `Platform_Photo` / `Platform_Video` / `Platform_Live` per §3.1. *(Spec A test 15 already asserts every entry resolves in `GearCatalog.asset`.)*
16. Full suite green (662 + 16 new = **678**, minus any renumbering from step 14); record the count, the T3 price table, and both archive SHAs in `STATUS.md`.

**Self-check performed.** I walked §1–§6 prose and confirmed every described behaviour has a numbered step: no-rename decision → step 7 · archive → 1 · tab bar and three panels → 7, 8, 9 · Bills moved verbatim with `BillsSectionView` unedited → 7 (+ the §2.3 binding rule) · the single `.bills-section` border change → 8 · one ScrollView per panel + the descendant-selector fix → 7, 8 · `display` not `visibility` → 8 · `_lastStoreTab` persistence and its default → 11, 12 · arrears auto-select → 12 · the `store-tab--alert` dot → 9 · back navigation unchanged → *no step needed by construction* (stated in §2.5) · signature ordering as a permutation → 4 (+ test 1) · `IsSignature` badge → 4 (VM) and 9 (view) · the shortfall "why" state → 5 (VM) and 9 (view) · the change-detection trap → 5 (+ test 4) · T3 assets → 13 · line `_tiers` append → 13 · widened coherence sweep → 14 · `_signatureGearLineIds` authoring → 15 · the `ICharacterPurchaseFlow` extension → 2 · `PurchaseFlowStatus`/`RestoreOutcome` → 2 · `NullCharacterPurchaseFlow` behaviour incl. synchronous `Nothing()` → 2 · `Grant` idempotency → 3 (+ test 16d) · six cards, three states, free-sibling line → 6 (+ tests 12, 15) · the 7-row CTA state machine incl. pending and deferred → 6 (VM) and 10 (view) · Restore placement/copy/three outcomes → 10 (+ test 16) · the 20 s timeout → 10 · toasts → 11 · the two legend lines → 7 (UXML), 8 (USS) · the price-glyph separation → 6 · the no-`Wallet` constructor → 6 (+ test 13) · the copy prohibition → 6 (+ test 14) · editor debug hooks → 9, 10. **§4.1's four walls and §4.6's pricing rationale are analysis, not behaviour, and correctly have no step.** Nothing in the prose is unbuilt.

---

## 9. Art request (for the human to price at the gate)

**Six new sprites, all pixel, art-bible governed. Zero new room slots, zero `RoomLayout` edits, zero new stock props.** *(Gated on the §4 sign-off — if the human rejects the tier-3 approach, this request is void and the three-new-lines reading costs 15 sprites instead.)*

| # | Asset | Purpose | Size / budget hint |
|---|---|---|---|
| 1 | `spr_icon_ringlight_t3` | Gear-row shop icon | **Match `spr_icon_ringlight_t2` exactly** in native px and palette; rendered through the shipped `.icon-16` class |
| 2 | `spr_prop_ringlight_t3` | Room diorama prop | Sits on the shipped `PropSlot_ringlight_slot` (anchor `(390,470)`, `_sortOrder 49`). `RoomDioramaView` reads `sprite.rect` at runtime, so a *larger* strobe is fine; if it needs a different anchor or paint order, add a `TierPlacement{Tier:3}` to that slot asset — **no code change either way** |
| 3 | `spr_icon_mic_t3` | Gear-row shop icon | Match `spr_icon_mic_t2` |
| 4 | `spr_prop_mic_t3` | Room diorama prop | `PropSlot_mic_slot` |
| 5 | `spr_icon_phone_t3` | Gear-row shop icon | Match `spr_icon_phone_t2` |
| 6 | `spr_prop_phone_t3` | Room diorama prop | `PropSlot_phone_slot` — ⚠ this slot already uses a per-tier override for the t1 "desk band"; a `TierPlacement{Tier:3}` is likely and is authored data, not code |

**Explicitly zero art needed for:** the Characters tab (reuses `CharacterSO._portrait` and `_selectCardArt` from Stages 2–3 — a cost already on the human's books), the tab bar (USS labels + a `border-bottom` underline; an accent-coloured dot for the arrears alert), the Restore button (`btn-secondary`), the `SIGNATURE` badge (a USS-tinted `.section-label`), and the shortfall label.

**Cost avoided by choosing tiers over lines:** the plan's three-new-lines reading would have required **15 sprites** (3 stock props + 6 tier props + 6 icons), **3 new `PropSlotSO` assets**, **3 `RoomLayout.asset` entries with hand-authored native-px anchors and paint orders**, and 3 new `_roomSlotId` values checked against the 19 shipped slots. This spec needs **6 sprites and nothing else.**

---

## 10. FLAGS

1. ✅ **F-C1 — RESOLVED AT THE GATE, 2026-08-26: APPROVED NARROWED.** Human ruling: un-reserve the Engagement **cap** for `mic_t3` only (+2); Engagement **baselines** remain reserved for the future staff line; amend `SPEC-content-gear.md` §12. Applied in §4.1 (wall 3), §4.3 (the asset field + the "not dead data" argument), §4.4 (`Σ CapFor` 30 → **32**, fill 80 % → **75 %**), §4.5 W2 (the extra point now goes to **E**, allocation `C5 V3 P5 E7`, `Σ‰ 8700`), tests 7, 9 and 10, and implementation steps 13, 14 and 14b. **Streamers now have a gear identity nobody else has: 8 points available on a 300‰ axis.** Original text follows for the record. — *a "streamer capture rig" that helps a streamer is not buildable under current rules, and this is the one thing only the human can unblock.* `livestream`'s heaviest weight is **Engagement 300‰** (Spec A §4.1), and SPEC-content-gear §11 lever 3 / §12 **reserve Engagement from gear entirely**. So the live platform is the one archetype gear structurally cannot serve, and `mic_t3` is a compromise that helps `livestream`'s *second* axis (P 175‰). **Cheapest resolution if the human wants a real streamer gear identity: un-reserve the Engagement *cap* (not the baseline) for exactly one line** — set `mic_t3._capBonusEngagement = 2`, raising `Σ CapFor` from 30 to 32, which *relaxes* the coherence invariant rather than straining it, and gives streamers an `E 8` allocation nobody else has. Cost: one line deleted from SPEC-content-gear §12, one field on one asset, one test value. **I did not do this** — it contradicts a ratified spec and that is the human's call.
2. **F-C2 — tier 3 buys ~7× less score per dollar than tier 2** (§4.6's table). Partly the intended diminishing-returns shape, partly a consequence of a saturated effect space. Measured in *posts* — the metric §3.D actually uses — T3 is cheaper than T2 was (3.8–4.6 posts vs 4–7), and it passes both wall rules. Lever: halve to `$720/$900/$1,080`.
3. **F-C3 — `pc` deliberately gets no tier 3.** Everything the pc line sells that is not baseline is `_stageTickReduction`, already at the hard max of 2. A `pc_t3` could only sell Creativity baseline, which is not that line's identity and would make it a second mic. Consequence: the catalog looks asymmetric (3 lines with 3 tiers, 1 with 2). If the human prefers symmetry, `pc_t3` at $2,520 with `_baselineCreativity 0.7 → 1.5` is the honest version — but it costs 2 more sprites.
4. **F-C4 — `ICharacterPurchaseFlow` is extended, not redesigned.** Five members appended; Spec B's five are untouched. If Stage 4 executes Spec B step 13 and this spec's step 2 in the same pass, author the full ten-member interface once and skip the intermediate state.
5. **F-C5 — arrears auto-selects the Bills tab**, overriding the remembered tab. New behaviour on a shipped screen, introduced because tabbing Bills would otherwise hide a debt that is currently always visible. Reversal is one `if`. The `store-tab--alert` dot alone may be enough.
6. **F-C6 — character prices are still not decided, and this spec deliberately does not decide them.** This tab renders **only** `TryGetLocalizedPrice`'s string and falls back to `PRICE UNAVAILABLE` — there is no authored price field anywhere, which is also what the IAP skill requires. The `Tier1`/`Tier2` enum is therefore **not rendered as a price** in v1.
7. **F-C7 — the 20 s restore timeout is invented, not measured.** It exists so the only App-Review-mandated control cannot be permanently disabled by a silent store. Real-device sandbox timing (Stage 5's human task) may want it longer.
8. **F-C8 — `GearLineSO._roomSlotId` is authored-and-unread.** All four assets carry values (`slot_desk_pc`, `slot_ringlight`, `slot_tripod`, `slot_desk_mic`) that match **no** shipped `PropSlotSO._id` (`pc_slot`, `ringlight_slot`, `phone_slot`, `mic_slot`); grep finds only the property declaration, no reader. Not this spec's problem — recorded so nobody "fixes" the T3 room props by editing a dead field, and so a future cleanup knows it is safe to archive.
9. **F-C9 (orchestrator) — the IAP skill was read from another project's package cache.** `implement-in-app-purchases` is not installed in this project; the architect read it from `Katafalk/Lightyears/Library/PackageCache/com.unity.purchasing@290a16a9a099/`. The API mapping in §5.2 is therefore against *that* package version. **Stage 5 must install Unity IAP into this project and re-verify the mapping before writing code** — a version skew would surface as compile errors, not silent breakage, but it should not be discovered mid-implementation.

---

## 11. Out of scope

Unity IAP package, receipt validation, tangle data, App Store Connect setup (Stage 5) · character prices and product ids (human, Stage 5) · the character-select screen and its locked-card bottom sheet (Spec B §7.1) · `pc_t3` and any tier 4 · staff, consumables, gear resale/refund · gear that touches Engagement or Freshness (F-C1; structurally impossible for Freshness) · new gear *lines* and any new `PropSlotSO`/`RoomLayout` authoring · a cash chip in the Store header · sale pricing, bundles, LiveOps · device-back handling · multi-slot saves · any change to `Game.Core`, the save schema, `BillsSectionView`, `RoomDioramaView`, or `GearEffects`.
