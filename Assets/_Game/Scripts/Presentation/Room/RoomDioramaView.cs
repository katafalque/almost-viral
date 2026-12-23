using System;
using System.Collections.Generic;
using Game.Core;
using Game.Data;
using Game.Presentation.Character;
using Game.Presentation.Pooling;
using Game.Presentation.Util;
using Game.Presentation.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Room
{
    /// <summary>
    /// Builds the room-v2 panoramic diorama (SPEC-room-v2.md): a 645x560 native canvas
    /// built from <see cref="RoomLayoutSO"/> slots in ascending sort order (§4.5/§5,
    /// paint order == child order), with the three character elements and the FX layer
    /// woven in at their fixed sorts (21 sleeping / 45 sitting / 50 standing / 70 fx) —
    /// nothing is re-ordered at runtime. Owns the free-follow camera (§2.3): deadzone +
    /// exponential follow via <see cref="RoomCameraMath"/>, applied as a whole-device-px
    /// style.translate on the diorama element (§3: pan the container, change nothing
    /// about picking — #bed-hit is a child of the diorama so hit-testing follows the
    /// translate). Public API unchanged from v1 apart from the ctor's layout argument.
    /// Inserted as the panel root's FIRST child by its own constructor.
    /// </summary>
    public sealed class RoomDioramaView
    {
        // §6 content-centre table: canvasX = live CharacterCentreX minus the animation's
        // own alpha-bbox centre-x (verified at import: idle bbox x[66,138] -> 102).
        private const float IdleContentCx = 102f;
        private const float WalkContentCxLeft = 100f;
        private const float WalkContentCxRight = 104f; // mirrored: 204-wide canvas centre reflects 100 -> 104
        private const float SelfieContentCx = 101f;
        private const float ThinkingContentCx = 102f;
        private const float CelebrateContentCx = 102f;

        /// <summary>Sitting content centre-x — confirmed by the artist's own composite:
        /// anchors.json canvas offset [368,253] with char_desk (470,450): 368+102=470.</summary>
        private const float SittingContentCx = 102f;

        /// <summary>Sleeping content centre-x, measured at import (§7 step 1:
        /// spr_char_sleeping_01 alpha bbox x[17,185] -> 101).</summary>
        private const float SleepingContentCx = 101f;

        /// <summary>Alpha-bbox bottom edge shared by every pose (§6: re-measured at
        /// import — idle/sitting/sleeping all bottom-edge 197; v1's 196 was the
        /// stale-unit bug, not carried over). canvasTop = baseY - 197.</summary>
        private const float ContentBottomY = 197f;

        /// <summary>SPEC-milestones.md §7.4: plaque pop-scale tween duration.</summary>
        private const float DecorPopDurationSeconds = 0.35f;

        private static readonly StyleScale IdentityScale = new StyleScale(new Scale(Vector3.one));

        // §5.2 FX spawn offsets — canvas-relative to the character element's own live anchor.
        private static readonly Vector2 SparkleOffset = new Vector2(62f, 18f);
        private static readonly float[] SparkleFrameDurationsSeconds = { 0.06f, 0.14f, 0.10f };

        private static readonly Vector2[] ThoughtDotOffsets =
        {
            new Vector2(124f, 12f), new Vector2(134f, 2f), new Vector2(147f, -11f),
        };
        private static readonly Vector2 ThoughtDotDrift = new Vector2(2f, -4f);
        private const float ThoughtDotStaggerSeconds = 0.18f;

        private static readonly Vector2[] ZzzOffsets =
        {
            new Vector2(30f, 130f), new Vector2(22f, 116f), new Vector2(13f, 99f),
        };
        private static readonly Vector2 ZzzDrift = new Vector2(-6f, -10f);
        private const float ZzzStaggerSeconds = 0.5f;

        /// <summary>One runtime slot per gear line (§4.7): sprites from
        /// GearLineSO/GearSO (unchanged tier-sprite source), placement resolved by
        /// <see cref="RoomSlotPlacement"/> against the PropSlotSO anchor/sort +
        /// per-tier overrides. A line whose overrides use a different sort (phone t1
        /// desk band) owns one element PER distinct sort, each at its fixed child
        /// index — visibility switches, children never re-order.</summary>
        private sealed class GearSlot
        {
            public string LineId;
            public readonly Dictionary<int, VisualElement> ElementsBySort = new Dictionary<int, VisualElement>();
            public Sprite StockSprite;
            public Sprite[] TierSprites;
            public float AnchorX;
            public float AnchorY;
            public int SortOrder;
            public TierPlacementData[] Overrides;
            public Vector2 RenderedCentreNativePx;
            public float RenderedWidthNativePx;
            public float RenderedHeightNativePx;
        }

        private readonly List<GearSlot> _gearSlots = new List<GearSlot>();

        /// <summary>SPEC-milestones.md §7.2: one wall-band slot per MilestoneDecor
        /// layout slot, anchored by the PropSlotSO (not the MilestoneSO's dead field).</summary>
        private sealed class MilestoneSlot
        {
            public string Id;
            public VisualElement Element;
            public Vector2 CentreNativePx;
            public float WidthNativePx;
            public float HeightNativePx;
            public bool PopActive;
            public float PopElapsed;
        }

        private readonly List<MilestoneSlot> _milestoneSlots = new List<MilestoneSlot>();

        private readonly RoomArtLibrarySO _art;
        private readonly AmbientStateMachine _ambient;
        private readonly RoomLayoutSO _layout;

        private readonly VisualElement _wrapper;
        private readonly VisualElement _diorama;
        private VisualElement _charSlot;
        private VisualElement _charSleepingSlot;
        private VisualElement _charSittingSlot;
        private VisualElement _fxLayer;
        private FxSpritePool _fxPool;
        private VisualElement _bedHit;
        private readonly VisualElement _tint;
        private Color _tintCurrent = new Color(0f, 0f, 0f, 0f);
        private Color _tintFrom = new Color(0f, 0f, 0f, 0f);
        private Color _tintTarget = new Color(0f, 0f, 0f, 0f);
        private float _tintElapsed;
        private float _tintDuration;
        private const float TintCrossFadeSeconds = 0.8f;

        /// <summary>The bed prop element itself — target of the Spec B §5 disabled
        /// shake (PLAN-room-hud-v2 Phase 5.2). Both it and <see cref="_bedHit"/> are
        /// children of the panning diorama, so the shake translate rides the camera
        /// translate for free (transform composition, same as picking).</summary>
        private VisualElement _bedElement;
        private bool _bedShakeActive;
        private float _bedShakeElapsed;

        /// <summary>Bed sprite centre in native canvas px, recorded while building the
        /// bed slot — PlayBedSparkleFx's target.</summary>
        private Vector2 _bedCentreNativePx = new Vector2(118f, 401.5f);

        // §2.3 camera state. _camX in native px [0, 387]; snap-vs-follow decided by the
        // frame-to-frame focus delta (> SnapThreshold => teleport => Snap).
        private float _camX;
        private float _lastFocusX;
        private bool _hasFocus;
        private float _panelWidth;
        private float _panelHeight;

        public event Action BedClicked;

        private readonly Flipbook _idleFlip;
        private readonly Flipbook _walkFlip;
        private readonly Flipbook _selfieFlip;
        private readonly Flipbook _thinkingFlip;
        private readonly Flipbook _sleepingFlip;
        private readonly Flipbook _celebrateFlip;
        private Flipbook _activeFlip;

        public RoomDioramaView(VisualElement root, RoomArtLibrarySO art, AmbientStateMachine ambient,
            GearCatalogSO gearCatalog = null, MilestoneCatalogSO milestoneCatalog = null, RoomLayoutSO layout = null)
        {
            _art = art;
            _ambient = ambient;
            _layout = layout;

            _wrapper = new VisualElement { name = "diorama-wrapper" };
            UIRootController.StretchToFill(_wrapper);
            // §3.3: belt-and-braces — no prop rendered or picked outside the panel rect, ever.
            _wrapper.style.overflow = Overflow.Hidden;
            root.Insert(0, _wrapper);

            VisualElement backdrop = new VisualElement { name = "diorama-backdrop", pickingMode = PickingMode.Ignore };
            backdrop.style.position = Position.Absolute;
            backdrop.style.left = 0; backdrop.style.top = 0; backdrop.style.right = 0; backdrop.style.bottom = 0;
            backdrop.style.backgroundColor = new StyleColor(new Color32(0x8C, 0x62, 0x43, 0xFF));
            _wrapper.Add(backdrop);

            _diorama = new VisualElement { name = "diorama", pickingMode = PickingMode.Ignore };
            _diorama.style.position = Position.Absolute;
            _diorama.style.left = 0;
            _wrapper.Add(_diorama);

            // SPEC-economy-time.md §8.1: the ambient day/night tint. Added as _wrapper's
            // LAST child (after diorama, before nothing) -- paint order is child order,
            // so the wash lands over every prop/character/FX and never disturbs
            // RoomSortOrders. PickingMode.Ignore + zero children means it cannot
            // contribute to a hit test; #bed-hit stays the diorama's own pickable child.
            _tint = new VisualElement { name = "room-ambient-tint", pickingMode = PickingMode.Ignore };
            _tint.style.position = Position.Absolute;
            _tint.style.left = 0; _tint.style.top = 0; _tint.style.right = 0; _tint.style.bottom = 0;
            _wrapper.Add(_tint);

            BuildFromLayout(gearCatalog, milestoneCatalog);

            _charSleepingSlot.style.display = DisplayStyle.None;
            _charSittingSlot.style.display = DisplayStyle.None;

            _idleFlip = BuildFlipbook(art.Idle);
            _walkFlip = BuildFlipbook(art.Walk);
            _selfieFlip = BuildFlipbook(art.Selfie);
            _thinkingFlip = BuildFlipbook(art.Thinking);
            _sleepingFlip = BuildFlipbook(art.Sleeping);
            _celebrateFlip = BuildFlipbook(art.Celebrate);

            _idleFlip.FrameEntered += idx => SetCharSlotSprite(_art.Idle.Frames[idx]);
            _walkFlip.FrameEntered += idx => SetCharSlotSprite(_art.Walk.Frames[idx]);
            _selfieFlip.FrameEntered += idx =>
            {
                SetCharSlotSprite(_art.Selfie.Frames[idx]);
                TryFireFx(_art.Selfie, idx, CurrentCharSlotOrigin(AmbientState.Selfie));
            };
            _thinkingFlip.FrameEntered += idx =>
            {
                SetCharSlotSprite(_art.Thinking.Frames[idx]);
                TryFireFx(_art.Thinking, idx, CurrentCharSlotOrigin(AmbientState.Thinking));
            };
            _sleepingFlip.FrameEntered += idx =>
            {
                if (_art.Sleeping.Frames[idx] != null) _charSleepingSlot.style.backgroundImage = new StyleBackground(_art.Sleeping.Frames[idx]);
                TryFireFx(_art.Sleeping, idx, SleepingCanvasOrigin());
            };
            _celebrateFlip.FrameEntered += idx =>
            {
                if (_art.Celebrate != null) SetCharSlotSprite(_art.Celebrate.Frames[idx]);
            };

            _ambient.StateChanged += (from, to) => ActivateState(to);
            ActivateState(_ambient.Current);

            // §2.3: initial camera = Snap of the initial focus (a "teleport" by definition).
            _lastFocusX = ComputeFocusX();
            _camX = RoomCameraMath.Snap(_lastFocusX);
            _hasFocus = true;

            _wrapper.RegisterCallback<GeometryChangedEvent>(evt => OnGeometryChanged(evt.newRect));
        }

        /// <summary>Builds every diorama child from the layout in merged sort order:
        /// shell(0), slots ascending, char elements at 21/45/50, fx at 70 (§5). Stable
        /// tie-break by build sequence so equal sorts keep authoring order.</summary>
        private void BuildFromLayout(GearCatalogSO gearCatalog, MilestoneCatalogSO milestoneCatalog)
        {
            var items = new List<(int sort, int seq, Action build)>();
            int seq = 0;

            items.Add((RoomSortOrders.Shell, seq++, BuildShell));

            if (_layout != null)
            {
                foreach (PropSlotSO slot in _layout.Slots)
                {
                    if (slot == null) continue;
                    PropSlotSO captured = slot;
                    switch (slot.Kind)
                    {
                        case RoomSlotKind.Static:
                            items.Add((slot.SortOrder, seq++, () => BuildStaticSlot(captured)));
                            break;
                        case RoomSlotKind.Gear:
                            GearSlot gear = CreateGearSlot(captured, gearCatalog);
                            if (gear == null) break;
                            items.Add((gear.SortOrder, seq++, () => BuildGearElement(gear, gear.SortOrder)));
                            foreach (TierPlacementData o in gear.Overrides)
                            {
                                if (o.SortOrder == gear.SortOrder || gear.ElementsBySort.ContainsKey(o.SortOrder)) continue;
                                int overrideSort = o.SortOrder;
                                // Reserve the child index now; ContainsKey guard above needs the key present.
                                gear.ElementsBySort[overrideSort] = null;
                                items.Add((overrideSort, seq++, () => BuildGearElement(gear, overrideSort)));
                            }
                            break;
                        case RoomSlotKind.MilestoneDecor:
                            items.Add((slot.SortOrder, seq++, () => BuildMilestoneSlot(captured, milestoneCatalog)));
                            break;
                    }
                }
            }

            items.Add((RoomSortOrders.CharSleeping, seq++, BuildSleepingSlot));
            items.Add((RoomSortOrders.CharSitting, seq++, BuildSittingSlot));
            items.Add((RoomSortOrders.CharStanding, seq++, BuildStandingSlot));
            items.Add((RoomSortOrders.Fx, seq++, BuildFxLayer));

            items.Sort((a, b) => a.sort != b.sort ? a.sort.CompareTo(b.sort) : a.seq.CompareTo(b.seq));
            foreach ((int, int, Action build) item in items) item.Item3();
        }

        private void BuildShell()
        {
            Sprite shell = _layout != null ? _layout.ShellSprite : null;
            var e = NewSpriteElement("room-shell");
            if (shell != null)
            {
                e.style.backgroundImage = new StyleBackground(shell);
                ApplyRect(e, RoomV2Metrics.ToPercentTopLeft(0f, 0f, RoomV2Metrics.CanvasW, RoomV2Metrics.CanvasH));
            }
            _diorama.Add(e);
        }

        private void BuildStaticSlot(PropSlotSO slot)
        {
            Sprite sprite = slot.StaticSprite;
            if (sprite == null) return;
            float w = sprite.rect.width;
            float h = sprite.rect.height;

            if (slot.TileXNativePx.Count > 0)
            {
                // garland_rail: the room's single top-left-anchored slot (§4.5 †) —
                // tiles repeat at the authored centre-x values along y = anchor.y.
                for (int i = 0; i < slot.TileXNativePx.Count; i++)
                {
                    var tile = NewSpriteElement($"prop-{slot.Id}-{i}");
                    tile.style.backgroundImage = new StyleBackground(sprite);
                    ApplyRect(tile, RoomV2Metrics.ToPercentTopLeft(slot.TileXNativePx[i] - w / 2f, slot.AnchorNativePx.y, w, h));
                    _diorama.Add(tile);
                }
                return;
            }

            var e = NewSpriteElement($"prop-{slot.Id}");
            e.style.backgroundImage = new StyleBackground(sprite);
            ApplyRect(e, RoomV2Metrics.ToPercent(slot.AnchorNativePx.x, slot.AnchorNativePx.y, w, h));
            _diorama.Add(e);

            if (slot.Id == "bed_slot")
            {
                _bedElement = e;
                _bedCentreNativePx = new Vector2(slot.AnchorNativePx.x, slot.AnchorNativePx.y - h / 2f);

                // §3.4: the ONLY pickable child. A child of the panning diorama, so
                // panel.Pick follows the translate — live exactly while on screen.
                _bedHit = new VisualElement { name = "bed-hit", pickingMode = PickingMode.Position };
                _bedHit.style.position = Position.Absolute;
                ApplyRect(_bedHit, RoomV2Metrics.ToPercent(slot.AnchorNativePx.x, slot.AnchorNativePx.y, w, h));
                _bedHit.RegisterCallback<ClickEvent>(_ => BedClicked?.Invoke());
                _diorama.Add(_bedHit);
            }
        }

        private GearSlot CreateGearSlot(PropSlotSO slot, GearCatalogSO gearCatalog)
        {
            GearLineSO line = FindGearLine(gearCatalog, slot.GearLineId);
            if (line == null) return null;

            IReadOnlyList<GearSO> tiers = line.Tiers;
            var tierSprites = new Sprite[tiers.Count];
            for (int i = 0; i < tiers.Count; i++)
            {
                tierSprites[i] = tiers[i] != null ? tiers[i].RoomPropSprite : null;
            }

            IReadOnlyList<TierPlacement> tierPlacements = slot.TierPlacements;
            var overrides = new TierPlacementData[tierPlacements.Count];
            for (int i = 0; i < tierPlacements.Count; i++)
            {
                overrides[i] = new TierPlacementData(tierPlacements[i].Tier,
                    tierPlacements[i].AnchorNativePx.x, tierPlacements[i].AnchorNativePx.y,
                    tierPlacements[i].SortOrder);
            }

            var gear = new GearSlot
            {
                LineId = line.Id,
                StockSprite = line.StockPropSprite,
                TierSprites = tierSprites,
                AnchorX = slot.AnchorNativePx.x,
                AnchorY = slot.AnchorNativePx.y,
                SortOrder = slot.SortOrder,
                Overrides = overrides,
            };
            _gearSlots.Add(gear);
            return gear;
        }

        private void BuildGearElement(GearSlot gear, int sort)
        {
            var e = NewSpriteElement($"gear-slot-{gear.LineId}-{sort}");
            e.style.display = DisplayStyle.None;
            gear.ElementsBySort[sort] = e;
            _diorama.Add(e);
        }

        private void BuildMilestoneSlot(PropSlotSO slot, MilestoneCatalogSO milestoneCatalog)
        {
            MilestoneSO milestone = FindMilestone(milestoneCatalog, slot.MilestoneId);
            if (milestone == null || milestone.DecorSprite == null) return;

            Sprite sprite = milestone.DecorSprite;
            float w = sprite.rect.width;
            float h = sprite.rect.height;

            var e = NewSpriteElement($"milestone-slot-{milestone.Id}");
            e.style.display = DisplayStyle.None;
            e.style.backgroundImage = new StyleBackground(sprite);
            ApplyRect(e, RoomV2Metrics.ToPercent(slot.AnchorNativePx.x, slot.AnchorNativePx.y, w, h));

            _milestoneSlots.Add(new MilestoneSlot
            {
                Id = milestone.Id,
                Element = e,
                CentreNativePx = new Vector2(slot.AnchorNativePx.x, slot.AnchorNativePx.y - h / 2f),
                WidthNativePx = w,
                HeightNativePx = h,
            });

            _diorama.Add(e);
        }

        private void BuildSleepingSlot()
        {
            _charSleepingSlot = NewSpriteElement("char-sleeping-slot");
            Vector2 origin = SleepingCanvasOrigin();
            ApplyRect(_charSleepingSlot, RoomV2Metrics.ToPercentTopLeft(origin.x, origin.y,
                RoomV2Metrics.CharCanvasSize, RoomV2Metrics.CharCanvasSize));
            if (_art.Sleeping != null && _art.Sleeping.Frames.Count > 0 && _art.Sleeping.Frames[0] != null)
            {
                _charSleepingSlot.style.backgroundImage = new StyleBackground(_art.Sleeping.Frames[0]);
            }
            _diorama.Add(_charSleepingSlot);
        }

        private void BuildSittingSlot()
        {
            _charSittingSlot = NewSpriteElement("char-sitting-slot");
            Vector2 anchor = _layout != null ? _layout.CharDeskAnchorNativePx : new Vector2(470f, 450f);
            ApplyRect(_charSittingSlot, RoomV2Metrics.ToPercentTopLeft(anchor.x - SittingContentCx, anchor.y - ContentBottomY,
                RoomV2Metrics.CharCanvasSize, RoomV2Metrics.CharCanvasSize));
            if (_art.CharSitting != null) _charSittingSlot.style.backgroundImage = new StyleBackground(_art.CharSitting);
            _diorama.Add(_charSittingSlot);
        }

        private void BuildStandingSlot()
        {
            _charSlot = NewSpriteElement("char-slot");
            ApplyRect(_charSlot, RoomV2Metrics.ToPercentTopLeft(
                _ambient.CharacterCentreX - IdleContentCx, StandingCanvasTop(),
                RoomV2Metrics.CharCanvasSize, RoomV2Metrics.CharCanvasSize));
            if (_art.Idle != null && _art.Idle.Frames.Count > 0 && _art.Idle.Frames[0] != null)
            {
                _charSlot.style.backgroundImage = new StyleBackground(_art.Idle.Frames[0]);
            }
            _diorama.Add(_charSlot);
        }

        /// <summary>FX layer sized to exactly 258x559 NATIVE px inside the 645x560
        /// diorama (width 258/645, height 559/560) so the untouched
        /// <see cref="FxSpritePool"/> — whose percent math divides by
        /// RoomAnchors.RoomW/RoomH = 258/559 — resolves its "room px" inputs 1:1 as
        /// native canvas px. Spawn calls therefore pass native 645x560 coordinates.</summary>
        private void BuildFxLayer()
        {
            _fxLayer = new VisualElement { name = "fx-layer", pickingMode = PickingMode.Ignore };
            _fxLayer.style.position = Position.Absolute;
            _fxLayer.style.left = 0; _fxLayer.style.top = 0;
            _fxLayer.style.width = new Length(RoomAnchors.RoomW / (float)RoomV2Metrics.CanvasW * 100f, LengthUnit.Percent);
            _fxLayer.style.height = new Length(RoomAnchors.RoomH / (float)RoomV2Metrics.CanvasH * 100f, LengthUnit.Percent);
            _diorama.Add(_fxLayer);
            _fxPool = new FxSpritePool(_fxLayer);
        }

        private static GearLineSO FindGearLine(GearCatalogSO catalog, string lineId)
        {
            if (catalog == null || string.IsNullOrEmpty(lineId)) return null;
            foreach (GearLineSO line in catalog.Lines)
            {
                if (line != null && line.Id == lineId) return line;
            }
            return null;
        }

        private static MilestoneSO FindMilestone(MilestoneCatalogSO catalog, string milestoneId)
        {
            if (catalog == null || string.IsNullOrEmpty(milestoneId)) return null;
            foreach (MilestoneSO m in catalog.Milestones)
            {
                if (m != null && m.Id == milestoneId) return m;
            }
            return null;
        }

        private float StandingCanvasTop()
        {
            float floorY = _layout != null ? _layout.CharacterFloorNativeY : RoomV2Metrics.CharacterFloorY;
            return floorY - ContentBottomY; // 470 - 197 = 273 for every standing pose
        }

        private Vector2 BedAnchor() =>
            _layout != null ? _layout.CharBedAnchorNativePx : new Vector2(110f, 399f);

        private Vector2 SleepingCanvasOrigin()
        {
            Vector2 bed = BedAnchor();
            return new Vector2(bed.x - SleepingContentCx, bed.y - ContentBottomY);
        }

        /// <summary>Recomputes the diorama box placement (§2.2) for the given wrapper rect.</summary>
        public void OnGeometryChanged(Rect wrapperRect)
        {
            _panelWidth = wrapperRect.width;
            _panelHeight = wrapperRect.height;
            if (_panelWidth <= 0f || _panelHeight <= 0f) return;

            _diorama.style.top = RoomV2Metrics.DioramaTopPx(_panelWidth, _panelHeight);
            _diorama.style.width = RoomV2Metrics.DioramaWidthPx(_panelWidth);
            _diorama.style.height = RoomV2Metrics.DioramaHeightPx(_panelWidth);
            ApplyCameraTranslate();
        }

        /// <summary>SPEC-title-screen.md §1.3: hides the room diorama while on the title
        /// screen (no room-relevant ambient state exists yet).</summary>
        public void SetVisible(bool visible)
        {
            _wrapper.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Tick(float deltaSeconds)
        {
            _activeFlip?.Tick(deltaSeconds);

            AmbientState current = _ambient.Current;
            if (IsStandingState(current)) UpdateCharSlotPosition(current);

            UpdateCamera(deltaSeconds);

            _fxPool.Tick(deltaSeconds);
            TickMilestonePops(deltaSeconds);
            TickBedShake(deltaSeconds);
            TickTint(deltaSeconds);
        }

        /// <summary>SPEC-economy-time.md §8.3: cross-fades the ambient tint toward
        /// <paramref name="target"/> over <see cref="TintCrossFadeSeconds"/> with
        /// Easing.EaseOutCubic, or applies immediately on boot / after RestoreTo / after
        /// catch-up (a fade there would animate days of light in under a second).</summary>
        public void SetAmbientTint(Rgba32 target, bool immediate)
        {
            var targetColor = new Color(target.R / 255f, target.G / 255f, target.B / 255f, target.A);
            if (immediate)
            {
                _tintCurrent = targetColor;
                _tintFrom = targetColor;
                _tintTarget = targetColor;
                _tintElapsed = 0f;
                _tintDuration = 0f;
                _tint.style.backgroundColor = new StyleColor(_tintCurrent);
                return;
            }

            _tintFrom = _tintCurrent;
            _tintTarget = targetColor;
            _tintElapsed = 0f;
            _tintDuration = TintCrossFadeSeconds;
        }

        private void TickTint(float deltaSeconds)
        {
            if (_tintElapsed >= _tintDuration) return;
            _tintElapsed += deltaSeconds;
            float t = _tintDuration <= 0f ? 1f : Easing.EaseOutCubic(_tintElapsed / _tintDuration);
            _tintCurrent = Color.LerpUnclamped(_tintFrom, _tintTarget, Mathf.Clamp01(t));
            _tint.style.backgroundColor = new StyleColor(_tintCurrent);
        }

#if UNITY_EDITOR
        /// <summary>Gate-evidence hook: the tint element itself, for the §14 real-click
        /// audit and RoomTint_DoesNotSwallowBedTap's structural half.</summary>
        public VisualElement DebugTintElement => _tint;
#endif

        /// <summary>Spec B §5 disabled shake (PLAN-room-hud-v2 Phase 5.2): tapping the
        /// bed while it is unavailable (day + energy ≥ CostPerPost) shakes the bed.
        /// Reuses the shop/profile denied-shake motion (<see cref="ShopMotion"/> — 3
        /// native px, 3 oscillations, 0.24s, decaying) so every "no" in the game moves
        /// the same way. Applied as a style.translate on the bed ELEMENT (and the
        /// coincident #bed-hit), never on the diorama container — the camera owns the
        /// container translate (§3.1) and the two must not fight.</summary>
        public void PlayBedDeniedShake()
        {
            _bedShakeActive = true;
            _bedShakeElapsed = 0f;
#if UNITY_EDITOR
            DebugBedShakeMaxAbsOffsetPx = 0f;
#endif
        }

        private void TickBedShake(float deltaSeconds)
        {
            if (!_bedShakeActive || _bedElement == null) return;

            _bedShakeElapsed += deltaSeconds;
            if (_bedShakeElapsed >= ShopMotion.ShakeDurationSeconds)
            {
                _bedShakeActive = false;
                _bedElement.style.translate = new Translate(0f, 0f);
                if (_bedHit != null) _bedHit.style.translate = new Translate(0f, 0f);
                return;
            }

            // ShakeOffsetUiPx is authored for the 5x UI (±15 ui px = ±3 native px);
            // rescale to this panel's device-px-per-native so the amplitude stays 3
            // native px at every resolution (device px per native = panelWidth / 258).
            float offsetDevicePx = ShopMotion.ShakeOffsetUiPx(_bedShakeElapsed) / 5f
                * (_panelWidth > 0f ? _panelWidth / RoomAnchors.RoomW : 5f);
            _bedElement.style.translate = new Translate(offsetDevicePx, 0f);
            if (_bedHit != null) _bedHit.style.translate = new Translate(offsetDevicePx, 0f);
#if UNITY_EDITOR
            float abs = offsetDevicePx < 0f ? -offsetDevicePx : offsetDevicePx;
            if (abs > DebugBedShakeMaxAbsOffsetPx) DebugBedShakeMaxAbsOffsetPx = abs;
#endif
        }

#if UNITY_EDITOR
        /// <summary>Gate-evidence hook (PLAN-room-hud-v2 Phase 5.2): the largest |x|
        /// translate the denied shake actually applied to the bed element, so an
        /// automated audit can prove the 0.24s shake ran without having to sample a
        /// live frame inside the window. Reset by <see cref="PlayBedDeniedShake"/>.</summary>
        public float DebugBedShakeMaxAbsOffsetPx { get; private set; }

        /// <summary>Gate-evidence hook: whether the denied shake is mid-flight.</summary>
        public bool DebugBedShakeActive => _bedShakeActive;
#endif

        /// <summary>§2.3 camera focus source per ambient state.</summary>
        private float ComputeFocusX()
        {
            switch (_ambient.Current)
            {
                case AmbientState.Sitting:
                    return _layout != null ? _layout.CharDeskAnchorNativePx.x : 470f;
                case AmbientState.Sleeping:
                    return BedAnchor().x;
                default:
                    return _ambient.CharacterCentreX;
            }
        }

        private void UpdateCamera(float deltaSeconds)
        {
            float focus = ComputeFocusX();
            if (!_hasFocus || Mathf.Abs(focus - _lastFocusX) > RoomCameraMath.SnapThreshold)
            {
                _camX = RoomCameraMath.Snap(focus); // teleport (state change / re-entry)
            }
            else
            {
                _camX = RoomCameraMath.Follow(_camX, focus, deltaSeconds);
            }
            _lastFocusX = focus;
            _hasFocus = true;
            ApplyCameraTranslate();
        }

        /// <summary>§3.1: pan via transform, not layout — translate is a transform-only
        /// change and panel.Pick walks worldTransform, so hit-testing follows it.</summary>
        private void ApplyCameraTranslate()
        {
            if (_panelWidth <= 0f) return;
            _diorama.style.translate = new Translate(RoomV2Metrics.TranslateXPx(_camX, _panelWidth), 0f);
        }

        private void ActivateState(AmbientState to)
        {
            _charSlot.style.display = IsStandingState(to) ? DisplayStyle.Flex : DisplayStyle.None;
            _charSleepingSlot.style.display = to == AmbientState.Sleeping ? DisplayStyle.Flex : DisplayStyle.None;
            _charSittingSlot.style.display = to == AmbientState.Sitting ? DisplayStyle.Flex : DisplayStyle.None;

            switch (to)
            {
                case AmbientState.Idle:
                    _activeFlip = _idleFlip;
                    _idleFlip.Reset();
                    _charSlot.style.scale = IdentityScale;
                    SetCharSlotSprite(_art.Idle.Frames[_idleFlip.FrameIndex]);
                    break;
                case AmbientState.Walk:
                    _activeFlip = _walkFlip;
                    _walkFlip.Reset();
                    ApplyWalkFacing();
                    SetCharSlotSprite(_art.Walk.Frames[_walkFlip.FrameIndex]);
                    break;
                case AmbientState.Selfie:
                    _activeFlip = _selfieFlip;
                    _selfieFlip.Reset();
                    _charSlot.style.scale = IdentityScale;
                    SetCharSlotSprite(_art.Selfie.Frames[_selfieFlip.FrameIndex]);
                    break;
                case AmbientState.Thinking:
                    _activeFlip = _thinkingFlip;
                    _thinkingFlip.Reset();
                    _charSlot.style.scale = IdentityScale;
                    SetCharSlotSprite(_art.Thinking.Frames[_thinkingFlip.FrameIndex]);
                    break;
                case AmbientState.Sleeping:
                    _activeFlip = _sleepingFlip;
                    _sleepingFlip.Reset();
                    if (_art.Sleeping.Frames[_sleepingFlip.FrameIndex] != null)
                        _charSleepingSlot.style.backgroundImage = new StyleBackground(_art.Sleeping.Frames[_sleepingFlip.FrameIndex]);
                    break;
                case AmbientState.Sitting:
                    _activeFlip = null;
                    break;
                case AmbientState.Celebrate:
                    // SPEC-milestones.md §7.3: null Celebrate anim falls back to a
                    // looping Idle render rather than a frozen frame.
                    if (_art.Celebrate != null)
                    {
                        _activeFlip = _celebrateFlip;
                        _celebrateFlip.Reset();
                        _charSlot.style.scale = IdentityScale;
                        SetCharSlotSprite(_art.Celebrate.Frames[_celebrateFlip.FrameIndex]);
                    }
                    else
                    {
                        _activeFlip = _idleFlip;
                        _idleFlip.Reset();
                        _charSlot.style.scale = IdentityScale;
                        SetCharSlotSprite(_art.Idle.Frames[_idleFlip.FrameIndex]);
                    }
                    break;
            }

            if (IsStandingState(to)) UpdateCharSlotPosition(to);
        }

        private void UpdateCharSlotPosition(AmbientState state)
        {
            float canvasX = ComputeStandingCanvasX(state, _ambient.CharacterCentreX, _ambient.FacingSign);
            ApplyRect(_charSlot, RoomV2Metrics.ToPercentTopLeft(canvasX, StandingCanvasTop(),
                RoomV2Metrics.CharCanvasSize, RoomV2Metrics.CharCanvasSize));

            if (state == AmbientState.Walk) ApplyWalkFacing();
        }

        private void ApplyWalkFacing()
        {
            float sign = _ambient.FacingSign > 0 ? -1f : 1f;
            _charSlot.style.scale = new StyleScale(new Scale(new Vector3(sign, 1f, 1f)));
        }

        private static float ComputeStandingCanvasX(AmbientState state, float centreX, int facingSign)
        {
            switch (state)
            {
                case AmbientState.Walk:
                    return centreX - (facingSign > 0 ? WalkContentCxRight : WalkContentCxLeft);
                case AmbientState.Selfie:
                    return centreX - SelfieContentCx;
                case AmbientState.Thinking:
                    return centreX - ThinkingContentCx;
                case AmbientState.Celebrate:
                    return centreX - CelebrateContentCx;
                default:
                    return centreX - IdleContentCx;
            }
        }

        private Vector2 CurrentCharSlotOrigin(AmbientState state)
        {
            float canvasX = ComputeStandingCanvasX(state, _ambient.CharacterCentreX, _ambient.FacingSign);
            return new Vector2(canvasX, StandingCanvasTop());
        }

        private void SetCharSlotSprite(Sprite sprite)
        {
            if (sprite != null) _charSlot.style.backgroundImage = new StyleBackground(sprite);
        }

        private void TryFireFx(CharacterAnimSO anim, int frameIndex, Vector2 originNativePx)
        {
            if (anim == null || anim.FxTriggerFrame != frameIndex || anim.FxKind == FxKind.None) return;

            switch (anim.FxKind)
            {
                case FxKind.Sparkle:
                    SpawnSparkle(originNativePx);
                    break;
                case FxKind.ThoughtDots:
                    SpawnThoughtDots(originNativePx);
                    break;
                case FxKind.Zzz:
                    SpawnZzz(originNativePx);
                    break;
            }
        }

        private void SpawnSparkle(Vector2 originNativePx)
        {
            Vector2 c = originNativePx + SparkleOffset;
            _fxPool.SpawnFlipbook(_art.SparkleFrames, SparkleFrameDurationsSeconds, c.x, c.y,
                lifetimeSeconds: 0.30f, driftRoomPx: Vector2.zero, scaleInSeconds: 0.12f, fadeOutSeconds: 0.08f,
                scaleInStartScale: 0.6f, useBackEaseScaleIn: true);
        }

        private void SpawnThoughtDots(Vector2 originNativePx)
        {
            for (int i = 0; i < ThoughtDotOffsets.Length && i < _art.ThoughtDots.Count; i++)
            {
                Sprite sprite = _art.ThoughtDots[i];
                Vector2 c = originNativePx + ThoughtDotOffsets[i];
                if (i == 0)
                {
                    SpawnThoughtDot(sprite, c);
                }
                else
                {
                    long delayMs = (long)(ThoughtDotStaggerSeconds * 1000 * i);
                    _fxLayer.schedule.Execute(() => SpawnThoughtDot(sprite, c)).StartingIn(delayMs);
                }
            }
        }

        private void SpawnThoughtDot(Sprite sprite, Vector2 c)
        {
            _fxPool.Spawn(sprite, c.x, c.y, lifetimeSeconds: 1.20f, driftRoomPx: ThoughtDotDrift,
                scaleInSeconds: 0.15f, fadeOutSeconds: 0.30f, scaleInStartScale: 0.5f, useBackEaseScaleIn: false);
        }

        private void SpawnZzz(Vector2 originNativePx)
        {
            for (int i = 0; i < ZzzOffsets.Length && i < _art.ZzzFrames.Count; i++)
            {
                Sprite sprite = _art.ZzzFrames[i];
                Vector2 c = originNativePx + ZzzOffsets[i];
                if (i == 0)
                {
                    SpawnZzzPuff(sprite, c);
                }
                else
                {
                    long delayMs = (long)(ZzzStaggerSeconds * 1000 * i);
                    _fxLayer.schedule.Execute(() => SpawnZzzPuff(sprite, c)).StartingIn(delayMs);
                }
            }
        }

        private void SpawnZzzPuff(Sprite sprite, Vector2 c)
        {
            _fxPool.Spawn(sprite, c.x, c.y, lifetimeSeconds: 2.40f, driftRoomPx: ZzzDrift,
                scaleInSeconds: 0.20f, fadeOutSeconds: 0.60f, scaleInStartScale: 0.7f, useBackEaseScaleIn: false);
        }

        private static bool IsStandingState(AmbientState s) =>
            s == AmbientState.Idle || s == AmbientState.Walk || s == AmbientState.Selfie ||
            s == AmbientState.Thinking || s == AmbientState.Celebrate;

        private static Flipbook BuildFlipbook(CharacterAnimSO anim)
        {
            if (anim == null) return new Flipbook(System.Array.Empty<float>(), LoopMode.Loop);
            return new Flipbook(anim.FrameDurationsSeconds, anim.LoopMode, anim.LoopDelayMs / 1000f);
        }

        private GearSlot FindGearSlot(string lineId)
        {
            for (int i = 0; i < _gearSlots.Count; i++)
            {
                if (_gearSlots[i].LineId == lineId) return _gearSlots[i];
            }
            return null;
        }

        /// <summary>§4.6/§4.7: resolves stock/tier sprite via the RoomPropSelection clamp
        /// contract and anchor/sort via <see cref="RoomSlotPlacement"/>; shows the
        /// element owned by the resolved sort and hides the line's others (phone t1 desk
        /// / t2 floor). Hidden entirely when the resolved sprite is null (legal for
        /// mic/phone/ringlight stock — F3). Called per line by UIRootController on
        /// purchase and from the EnterGameplay load loop.</summary>
        public void SetGearTier(string lineId, int ownedTier)
        {
            GearSlot slot = FindGearSlot(lineId);
            if (slot == null) return;

            SlotPlacement placement = RoomSlotPlacement.Resolve(ownedTier, slot.TierSprites.Length,
                slot.StockSprite != null, slot.AnchorX, slot.AnchorY, slot.SortOrder, slot.Overrides);

            Sprite sprite = placement.TierIndex < 0 ? slot.StockSprite : slot.TierSprites[placement.TierIndex];

            if (!placement.Visible || sprite == null)
            {
                foreach (KeyValuePair<int, VisualElement> kv in slot.ElementsBySort)
                {
                    if (kv.Value != null) kv.Value.style.display = DisplayStyle.None;
                }
                slot.RenderedWidthNativePx = 0f;
                slot.RenderedHeightNativePx = 0f;
                return;
            }

            float w = sprite.rect.width;
            float h = sprite.rect.height;

            foreach (KeyValuePair<int, VisualElement> kv in slot.ElementsBySort)
            {
                if (kv.Value == null) continue;
                if (kv.Key == placement.SortOrder)
                {
                    kv.Value.style.display = DisplayStyle.Flex;
                    kv.Value.style.backgroundImage = new StyleBackground(sprite);
                    ApplyRect(kv.Value, RoomV2Metrics.ToPercent(placement.AnchorX, placement.AnchorY, w, h));
                }
                else
                {
                    kv.Value.style.display = DisplayStyle.None;
                }
            }

            slot.RenderedWidthNativePx = w;
            slot.RenderedHeightNativePx = h;
            slot.RenderedCentreNativePx = new Vector2(placement.AnchorX, placement.AnchorY - h * 0.5f);
        }

        /// <summary>SPEC-shop-room.md §6 J2: 3 pooled sparkles staggered 0/100/200ms at
        /// offsets relative to the slot's current rendered centre. No-op if unplaced.</summary>
        public void PlayGearSwapFx(string lineId)
        {
            GearSlot slot = FindGearSlot(lineId);
            if (slot == null || slot.RenderedWidthNativePx <= 0f) return;

            Vector2 c = slot.RenderedCentreNativePx;
            float w = slot.RenderedWidthNativePx;
            float h = slot.RenderedHeightNativePx;

            SpawnGearSwapSparkle(c + new Vector2(-w / 4f, -h / 4f), 0);
            SpawnGearSwapSparkle(c + new Vector2(w / 4f, 0f), 100);
            SpawnGearSwapSparkle(c + new Vector2(0f, h / 4f), 200);
        }

        private void SpawnGearSwapSparkle(Vector2 centreNativePx, long delayMs)
        {
            if (delayMs <= 0)
            {
                SpawnGearSwapSparkleNow(centreNativePx);
            }
            else
            {
                _fxLayer.schedule.Execute(() => SpawnGearSwapSparkleNow(centreNativePx)).StartingIn(delayMs);
            }
        }

        private void SpawnGearSwapSparkleNow(Vector2 c)
        {
            _fxPool.SpawnFlipbook(_art.SparkleFrames, SparkleFrameDurationsSeconds, c.x, c.y,
                lifetimeSeconds: 0.42f, driftRoomPx: Vector2.zero, scaleInSeconds: 0.14f, fadeOutSeconds: 0.12f,
                scaleInStartScale: 0.55f, useBackEaseScaleIn: true);
        }

        /// <summary>SPEC-energy.md §7 "Low" juice: one sparkle centred on the bed.</summary>
        public void PlayBedSparkleFx()
        {
            _fxPool.SpawnFlipbook(_art.SparkleFrames, SparkleFrameDurationsSeconds, _bedCentreNativePx.x, _bedCentreNativePx.y,
                lifetimeSeconds: 0.42f, driftRoomPx: Vector2.zero, scaleInSeconds: 0.14f, fadeOutSeconds: 0.12f,
                scaleInStartScale: 0.55f, useBackEaseScaleIn: true);
        }

        private MilestoneSlot FindMilestoneSlot(string milestoneId)
        {
            for (int i = 0; i < _milestoneSlots.Count; i++)
            {
                if (_milestoneSlots[i].Id == milestoneId) return _milestoneSlots[i];
            }
            return null;
        }

        /// <summary>SPEC-milestones.md §7.2: display Flex/None; no-op on unknown id.</summary>
        public void SetMilestoneDecor(string milestoneId, bool claimed)
        {
            MilestoneSlot slot = FindMilestoneSlot(milestoneId);
            if (slot == null) return;
            slot.Element.style.display = claimed ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>SPEC-milestones.md §7.2: pop + 3 sparkles (gear-swap sparkle reused).</summary>
        public void PlayMilestoneDecorFx(string milestoneId)
        {
            MilestoneSlot slot = FindMilestoneSlot(milestoneId);
            if (slot == null) return;

            slot.PopActive = true;
            slot.PopElapsed = 0f;

            Vector2 c = slot.CentreNativePx;
            float w = slot.WidthNativePx;
            float h = slot.HeightNativePx;

            SpawnGearSwapSparkle(c + new Vector2(-w / 4f, -h / 4f), 0);
            SpawnGearSwapSparkle(c + new Vector2(w / 4f, 0f), 100);
            SpawnGearSwapSparkle(c + new Vector2(0f, h / 4f), 200);
        }

        private void TickMilestonePops(float deltaSeconds)
        {
            for (int i = 0; i < _milestoneSlots.Count; i++)
            {
                MilestoneSlot slot = _milestoneSlots[i];
                if (!slot.PopActive) continue;

                slot.PopElapsed += deltaSeconds;
                float t = slot.PopElapsed / DecorPopDurationSeconds;
                if (t >= 1f)
                {
                    slot.PopActive = false;
                    slot.Element.style.scale = IdentityScale;
                    continue;
                }

                float scale = CelebrationMotion.DecorPopScale(Easing.Clamp01(t));
                slot.Element.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
            }
        }

#if UNITY_EDITOR
        /// <summary>Gate-evidence hook mirroring UIRootController's DebugForce*
        /// precedent — proves the RoomDioramaView.BedClicked wiring specifically.</summary>
        public void DebugForceBedClicked() => BedClicked?.Invoke();

        /// <summary>Gate-evidence hook: the bed-hit element's resolved world rect.</summary>
        public Rect DebugBedHitWorldBound => _bedHit != null ? _bedHit.worldBound : default;

        /// <summary>Gate-evidence hook (room-v2): the live camera x in native px.</summary>
        public float DebugCamX => _camX;
#endif

        private static VisualElement NewSpriteElement(string name)
        {
            var e = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            e.style.backgroundPositionX = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            e.style.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            e.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
            e.style.backgroundRepeat = new StyleBackgroundRepeat(new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat));
            return e;
        }

        private static void ApplyRect(VisualElement e, RoomRectPercent r)
        {
            e.style.left = new Length(r.LeftPercent, LengthUnit.Percent);
            e.style.top = new Length(r.TopPercent, LengthUnit.Percent);
            e.style.width = new Length(r.WidthPercent, LengthUnit.Percent);
            e.style.height = new Length(r.HeightPercent, LengthUnit.Percent);
        }
    }
}
