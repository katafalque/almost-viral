using System.Collections.Generic;
using Game.Presentation.Util;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Pooling
{
    /// <summary>
    /// Pooled like-burst popups (SPEC §6.4 juice minimums): prewarm 32, hard cap 12
    /// concurrent regardless of the tick's like magnitude — a several-thousand-like
    /// tick still spawns at most a couple of hearts, never one object per like.
    /// Steady state (after prewarm) allocates nothing: pooled VisualElements and pooled
    /// ActiveHeart wrappers are both reused, Tick() never calls `new`.
    ///
    /// PLAN-ui-pixel Phase 2 §4: the smooth single-sprite tinted heart was replaced with
    /// a 3-frame pixel flipbook (fx_heart_burst_01..03, pre-colored coral in the kit — no
    /// runtime tint needed). Frame-swap technique mirrors <see cref="FxSpritePool"/>'s
    /// UpdateFlipbookFrame (equal-thirds split over the 0.8s lifetime); this class keeps its
    /// own local-pixel-coordinate rise+fade animation (per-card, not room-percent-based like
    /// FxSpritePool, which is why the two pools stay separate rather than merging).
    /// </summary>
    public sealed class HeartBurstPool
    {
        private const int PrewarmCount = 32;
        private const int HardCap = 12;
        private const float LifetimeSeconds = 0.8f;
        private const float RiseDistance = 300f; // x5 (PLAN-ui-pixel Phase 2 revision, defect 1 — pixel density fix)
        private const float HeartSize = 140f; // 28px native fx_heart_burst_0N x5 = 140, per defect 1's own worked example

        private sealed class ActiveHeart
        {
            public VisualElement Element;
            public float Elapsed;
            public float StartTop;
        }

        private readonly VisualElement _idleHolder;
        private readonly IReadOnlyList<Sprite> _heartFrames;
        private readonly ObjectPool<VisualElement> _pool;
        private readonly List<ActiveHeart> _active = new List<ActiveHeart>();
        private readonly Stack<ActiveHeart> _wrapperPool = new Stack<ActiveHeart>();

        /// <param name="heartFrames">3-frame pixel flipbook (fx_heart_burst_01/02/03), shown in
        /// order over equal thirds of the 0.8s lifetime. A null/empty list falls back to no
        /// image (matches the old sprite-agnostic null-safety).</param>
        public HeartBurstPool(VisualElement idleHolder, IReadOnlyList<Sprite> heartFrames)
        {
            _idleHolder = idleHolder;
            _heartFrames = heartFrames;
            _pool = new ObjectPool<VisualElement>(CreateHeart, prewarm: PrewarmCount, hardCap: HardCap);

            for (int i = 0; i < HardCap; i++) _wrapperPool.Push(new ActiveHeart());
        }

        private VisualElement CreateHeart()
        {
            var e = new VisualElement();
            e.AddToClassList("heart-popup");
            e.pickingMode = PickingMode.Ignore;
            e.style.position = Position.Absolute;
            e.style.width = HeartSize;
            e.style.height = HeartSize;
            e.style.display = DisplayStyle.None;
            e.style.backgroundPositionX = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            e.style.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            e.style.backgroundRepeat = new StyleBackgroundRepeat(new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat));
            e.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Contain));
            if (_heartFrames != null && _heartFrames.Count > 0 && _heartFrames[0] != null)
            {
                e.style.backgroundImage = new StyleBackground(_heartFrames[0]);
            }
            _idleHolder.Add(e);
            return e;
        }

        /// <summary>Equal-thirds frame index for elapsed/lifetime — same split technique as
        /// <see cref="FxSpritePool"/>'s UpdateFlipbookFrame, sized to this pool's fixed 3-frame set.</summary>
        private Sprite FrameFor(float elapsed)
        {
            if (_heartFrames == null || _heartFrames.Count == 0) return null;
            int count = _heartFrames.Count;
            float step = LifetimeSeconds / count;
            int index = Mathf.Clamp((int)(elapsed / step), 0, count - 1);
            return _heartFrames[index];
        }

        /// <summary>Spawns one heart as a child of <paramref name="parent"/> at its local
        /// coordinates. No-ops silently once the hard cap is reached. No tint parameter any
        /// more (PLAN-ui-pixel Phase 2 §4): the kit's fx_heart_burst frames are pre-colored
        /// coral, so a runtime tint would just shift their baked hue.</summary>
        public void Spawn(VisualElement parent, Vector2 localPosition)
        {
            if (parent == null) return;
            if (!_pool.TryGet(out VisualElement e)) return;

            if (e.parent != parent)
            {
                e.RemoveFromHierarchy();
                parent.Add(e);
            }

            float left = localPosition.x - HeartSize * 0.5f;
            float top = localPosition.y - HeartSize * 0.5f;

            e.style.display = DisplayStyle.Flex;
            e.style.left = left;
            e.style.top = top;
            e.style.opacity = 1f;
            e.style.backgroundImage = new StyleBackground(FrameFor(0f));
            e.style.scale = new StyleScale(new Scale(Vector3.one));

            ActiveHeart h = _wrapperPool.Count > 0 ? _wrapperPool.Pop() : new ActiveHeart();
            h.Element = e;
            h.Elapsed = 0f;
            h.StartTop = top;
            _active.Add(h);
        }

        public void Tick(float deltaTime)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ActiveHeart h = _active[i];
                h.Elapsed += deltaTime;
                float t = h.Elapsed / LifetimeSeconds;

                if (t >= 1f)
                {
                    h.Element.style.display = DisplayStyle.None;
                    if (h.Element.parent != _idleHolder)
                    {
                        h.Element.RemoveFromHierarchy();
                        _idleHolder.Add(h.Element);
                    }
                    _pool.Release(h.Element);
                    _active.RemoveAt(i);
                    h.Element = null;
                    _wrapperPool.Push(h);
                    continue;
                }

                float eased = Easing.EaseOutCubic(t);
                h.Element.style.top = h.StartTop - RiseDistance * eased;
                h.Element.style.opacity = 1f - t;
                h.Element.style.backgroundImage = new StyleBackground(FrameFor(h.Elapsed));
            }
        }
    }
}
