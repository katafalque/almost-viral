using System.Collections.Generic;
using Game.Presentation.Room;
using Game.Presentation.Util;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Pooling
{
    /// <summary>
    /// Pooled ambient FX (sparkle / thought-dots / zzz) — SPEC-pixel-pivot-phase4 §5.1, modeled
    /// 1:1 on <see cref="HeartBurstPool"/>: same <see cref="ObjectPool{T}"/>, same
    /// wrapper-recycling so steady state allocates nothing (prewarm 8, hard cap 12).
    /// Spawn-site parameters (exact positions, per-animation drift/lifetime — §5.2) are supplied
    /// by the caller and wired by RoomDioramaView in dispatch 4b; this class only owns the
    /// generic pooled-element lifecycle: scale-in ease, linear tail fade, and eased room-px
    /// drift re-converted to percent-of-diorama every tick so FX scale with the diorama on every
    /// device (§2.2).
    /// </summary>
    public sealed class FxSpritePool
    {
        private const int PrewarmCount = 8;
        private const int HardCap = 12;

        private sealed class ActiveFx
        {
            public VisualElement Element;
            public float Elapsed;
            public float LifetimeSeconds;
            public float RoomX;
            public float RoomY;
            public float WidthRoomPx;
            public float HeightRoomPx;
            public Vector2 DriftRoomPx;
            public float ScaleInSeconds;
            public float FadeOutSeconds;

            // §5.2/§5.3 per-FX nuance (dispatch-4b addition over the 4a baseline, which
            // hardcoded EaseOutCubic from a 0 start scale for every FX): the sparkle is the
            // only FX that scale-ins with EaseOutBack from a non-zero start scale.
            public float ScaleInStartScale;
            public bool UseBackEaseScaleIn;

            // §5.2 sparkle: "one pooled instance whose own 3-sprite Flipbook plays
            // sparkle_01/02/03" — an internal frame sequence played out over the FX's own
            // lifetime, layered under the pool's scale/fade/drift handling. Null for every
            // other (single-sprite) FX.
            public IReadOnlyList<Sprite> Frames;
            public IReadOnlyList<float> FrameDurationsSeconds;
        }

        private readonly VisualElement _fxLayer;
        private readonly ObjectPool<VisualElement> _pool;
        private readonly List<ActiveFx> _active = new List<ActiveFx>();
        private readonly Stack<ActiveFx> _wrapperPool = new Stack<ActiveFx>();

        public FxSpritePool(VisualElement fxLayer)
        {
            _fxLayer = fxLayer;
            _pool = new ObjectPool<VisualElement>(CreateElement, prewarm: PrewarmCount, hardCap: HardCap);

            for (int i = 0; i < HardCap; i++) _wrapperPool.Push(new ActiveFx());
        }

        private VisualElement CreateElement()
        {
            var e = new VisualElement();
            e.AddToClassList("fx-sprite");
            e.pickingMode = PickingMode.Ignore;
            e.style.position = Position.Absolute;
            e.style.display = DisplayStyle.None;
            e.style.backgroundPositionX = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            e.style.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            e.style.backgroundRepeat = new StyleBackgroundRepeat(new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat));
            e.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Contain));
            _fxLayer.Add(e);
            return e;
        }

        /// <summary>Spawns one pooled, single-sprite FX element (thought dots, zzz). <paramref
        /// name="roomX"/>/<paramref name="roomY"/> are the sprite's CENTRE in room-grid px
        /// (§5.1). <paramref name="scaleInStartScale"/> is the scale the FX pops in FROM (§5.2:
        /// thought dots 0.5, zzz 0.7); scale-in always eases with <see
        /// cref="Util.Easing.EaseOutCubic"/> here — pass <paramref name="useBackEaseScaleIn"/> =
        /// true only for the sparkle's <see cref="Util.Easing.EaseOutBack"/> pop (§5.3: every
        /// other ambient FX stays on the gentler cubic ease). No-ops silently once the hard cap
        /// of concurrent FX is reached.</summary>
        public void Spawn(Sprite sprite, float roomX, float roomY, float lifetimeSeconds,
            Vector2 driftRoomPx, float scaleInSeconds, float fadeOutSeconds,
            float scaleInStartScale = 0f, bool useBackEaseScaleIn = false)
        {
            if (sprite == null) return;
            if (!TryAcquire(out VisualElement e, out ActiveFx fx)) return;

            e.style.backgroundImage = new StyleBackground(sprite);

            fx.LifetimeSeconds = lifetimeSeconds;
            fx.RoomX = roomX;
            fx.RoomY = roomY;
            fx.WidthRoomPx = sprite.rect.width;
            fx.HeightRoomPx = sprite.rect.height;
            fx.DriftRoomPx = driftRoomPx;
            fx.ScaleInSeconds = scaleInSeconds;
            fx.FadeOutSeconds = fadeOutSeconds;
            fx.ScaleInStartScale = scaleInStartScale;
            fx.UseBackEaseScaleIn = useBackEaseScaleIn;
            fx.Frames = null;
            fx.FrameDurationsSeconds = null;

            ApplyPlacement(fx);
            _active.Add(fx);
        }

        /// <summary>Spawns one pooled FX element that plays its own internal frame sequence over
        /// its lifetime (§5.2 sparkle: "one pooled instance whose own 3-sprite Flipbook plays
        /// sparkle_01/02/03"). <paramref name="frames"/>/<paramref name="frameDurationsSeconds"/>
        /// are parallel arrays; <paramref name="roomX"/>/<paramref name="roomY"/> are the FX's
        /// CENTRE in room-grid px, sized from whichever frame is currently showing so each
        /// phase's own bbox stays centred.</summary>
        public void SpawnFlipbook(IReadOnlyList<Sprite> frames, IReadOnlyList<float> frameDurationsSeconds,
            float roomX, float roomY, float lifetimeSeconds, Vector2 driftRoomPx,
            float scaleInSeconds, float fadeOutSeconds, float scaleInStartScale = 0f, bool useBackEaseScaleIn = false)
        {
            if (frames == null || frames.Count == 0 || frames[0] == null) return;
            if (!TryAcquire(out VisualElement e, out ActiveFx fx)) return;

            e.style.backgroundImage = new StyleBackground(frames[0]);

            fx.LifetimeSeconds = lifetimeSeconds;
            fx.RoomX = roomX;
            fx.RoomY = roomY;
            fx.WidthRoomPx = frames[0].rect.width;
            fx.HeightRoomPx = frames[0].rect.height;
            fx.DriftRoomPx = driftRoomPx;
            fx.ScaleInSeconds = scaleInSeconds;
            fx.FadeOutSeconds = fadeOutSeconds;
            fx.ScaleInStartScale = scaleInStartScale;
            fx.UseBackEaseScaleIn = useBackEaseScaleIn;
            fx.Frames = frames;
            fx.FrameDurationsSeconds = frameDurationsSeconds;

            ApplyPlacement(fx);
            _active.Add(fx);
        }

        private bool TryAcquire(out VisualElement e, out ActiveFx fx)
        {
            if (!_pool.TryGet(out e))
            {
                fx = null;
                return false;
            }

            if (e.parent != _fxLayer)
            {
                e.RemoveFromHierarchy();
                _fxLayer.Add(e);
            }

            e.style.display = DisplayStyle.Flex;

            fx = _wrapperPool.Count > 0 ? _wrapperPool.Pop() : new ActiveFx();
            fx.Element = e;
            fx.Elapsed = 0f;
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ActiveFx fx = _active[i];
                fx.Elapsed += deltaSeconds;
                float t = fx.LifetimeSeconds > 0f ? fx.Elapsed / fx.LifetimeSeconds : 1f;

                if (t >= 1f)
                {
                    fx.Element.style.display = DisplayStyle.None;
                    if (fx.Element.parent != _fxLayer)
                    {
                        fx.Element.RemoveFromHierarchy();
                        _fxLayer.Add(fx.Element);
                    }
                    _pool.Release(fx.Element);
                    _active.RemoveAt(i);
                    fx.Element = null;
                    _wrapperPool.Push(fx);
                    continue;
                }

                if (fx.Frames != null && fx.Frames.Count > 0)
                {
                    UpdateFlipbookFrame(fx);
                }

                ApplyPlacement(fx);
            }
        }

        private static void UpdateFlipbookFrame(ActiveFx fx)
        {
            float cursor = 0f;
            int frameIndex = fx.Frames.Count - 1;
            for (int i = 0; i < fx.FrameDurationsSeconds.Count && i < fx.Frames.Count; i++)
            {
                cursor += fx.FrameDurationsSeconds[i];
                if (fx.Elapsed < cursor)
                {
                    frameIndex = i;
                    break;
                }
            }

            Sprite frame = fx.Frames[frameIndex];
            fx.Element.style.backgroundImage = new StyleBackground(frame);
            fx.WidthRoomPx = frame.rect.width;
            fx.HeightRoomPx = frame.rect.height;
        }

        private static void ApplyPlacement(ActiveFx fx)
        {
            float scale = 1f;
            if (fx.ScaleInSeconds > 0f)
            {
                float scaleT = Easing.Clamp01(fx.Elapsed / fx.ScaleInSeconds);
                float eased = fx.UseBackEaseScaleIn ? Easing.EaseOutBack(scaleT) : Easing.EaseOutCubic(scaleT);
                scale = fx.ScaleInStartScale + (1f - fx.ScaleInStartScale) * eased;
            }

            float opacity = 1f;
            if (fx.FadeOutSeconds > 0f && fx.LifetimeSeconds > 0f)
            {
                float fadeStart = fx.LifetimeSeconds - fx.FadeOutSeconds;
                if (fx.Elapsed > fadeStart)
                {
                    float fadeT = Easing.Clamp01((fx.Elapsed - fadeStart) / fx.FadeOutSeconds);
                    opacity = 1f - fadeT;
                }
            }

            float driftT = fx.LifetimeSeconds > 0f
                ? Easing.EaseOutCubic(Easing.Clamp01(fx.Elapsed / fx.LifetimeSeconds))
                : 0f;
            float roomX = fx.RoomX + fx.DriftRoomPx.x * driftT;
            float roomY = fx.RoomY + fx.DriftRoomPx.y * driftT;

            float leftPercent = (roomX - fx.WidthRoomPx * 0.5f) / RoomAnchors.RoomW * 100f;
            float topPercent = (roomY - fx.HeightRoomPx * 0.5f) / RoomAnchors.RoomH * 100f;
            float widthPercent = fx.WidthRoomPx / RoomAnchors.RoomW * 100f;
            float heightPercent = fx.HeightRoomPx / RoomAnchors.RoomH * 100f;

            fx.Element.style.left = new Length(leftPercent, LengthUnit.Percent);
            fx.Element.style.top = new Length(topPercent, LengthUnit.Percent);
            fx.Element.style.width = new Length(widthPercent, LengthUnit.Percent);
            fx.Element.style.height = new Length(heightPercent, LengthUnit.Percent);
            fx.Element.style.opacity = opacity;
            fx.Element.style.scale = new StyleScale(new Scale(Vector3.one * scale));
        }
    }
}
