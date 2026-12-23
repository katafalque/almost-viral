using System.Collections.Generic;
using Game.Presentation.Util;
using Game.Presentation.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Pooling
{
    /// <summary>SPEC-milestones.md §7.4: confetti above the celebration card. FxSpritePool
    /// cannot be reused — hard cap 12 and it lives on the diorama layer *below* every
    /// screen (F0.10). New pool, modelled on HeartBurstPool/FxSpritePool: prewarm 16,
    /// hard cap 16, wrapper recycling (zero steady-state alloc). No rotation — a pixel
    /// sprite rotating breaks the pixel grid; variety comes from 3 sprites + sway only.</summary>
    public sealed class ConfettiPool
    {
        private const int PieceCount = 16;

        private sealed class ActivePiece
        {
            public VisualElement Element;
            public float Elapsed;
            public float DelaySeconds;
            public float FallSeconds;
            public float XNormalized;
            public float SwayAmplitude;
        }

        private readonly VisualElement _layer;
        private readonly IReadOnlyList<Sprite> _sprites;
        private readonly ObjectPool<VisualElement> _pool;
        private readonly List<ActivePiece> _active = new List<ActivePiece>();
        private readonly Stack<ActivePiece> _wrapperPool = new Stack<ActivePiece>();

        private const float SpawnY = -0.05f;
        private const float FallEndY = 1.05f;
        private const float SwayFrequencyHz = 1.5f;
        private const float FadeSeconds = 0.4f;

        public ConfettiPool(VisualElement layer, IReadOnlyList<Sprite> sprites)
        {
            _layer = layer;
            _sprites = sprites;
            _pool = new ObjectPool<VisualElement>(CreateElement, prewarm: PieceCount, hardCap: PieceCount);
            for (int i = 0; i < PieceCount; i++) _wrapperPool.Push(new ActivePiece());
        }

        private VisualElement CreateElement()
        {
            var e = new VisualElement();
            e.pickingMode = PickingMode.Ignore;
            e.style.position = Position.Absolute;
            e.style.display = DisplayStyle.None;
            e.style.backgroundPositionX = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            e.style.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            e.style.backgroundRepeat = new StyleBackgroundRepeat(new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat));
            e.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Contain));
            _layer.Add(e);
            return e;
        }

        /// <summary>Clears any in-flight pieces, then plans and spawns a fresh 16-piece
        /// burst from the given deterministic seed.</summary>
        public void Play(ulong seed)
        {
            Clear();
            if (_sprites == null || _sprites.Count == 0) return;

            CelebrationMotion.ConfettiPiece[] plan = CelebrationMotion.BuildConfettiPlan(PieceCount, seed);
            for (int i = 0; i < plan.Length; i++)
            {
                if (!_pool.TryGet(out VisualElement e)) break;

                Sprite sprite = _sprites[plan[i].SpriteIndex % _sprites.Count];
                e.style.backgroundImage = new StyleBackground(sprite);
                e.style.width = new Length(sprite.rect.width * 5f, LengthUnit.Pixel);
                e.style.height = new Length(sprite.rect.height * 5f, LengthUnit.Pixel);
                e.style.display = DisplayStyle.None; // hidden until its own delay elapses

                ActivePiece piece = _wrapperPool.Count > 0 ? _wrapperPool.Pop() : new ActivePiece();
                piece.Element = e;
                piece.Elapsed = 0f;
                piece.DelaySeconds = plan[i].DelaySeconds;
                piece.FallSeconds = plan[i].FallSeconds;
                piece.XNormalized = plan[i].XNormalized;
                piece.SwayAmplitude = plan[i].SwayAmplitude;
                _active.Add(piece);
            }
        }

        public void Tick(float deltaSeconds)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ActivePiece piece = _active[i];
                piece.Elapsed += deltaSeconds;

                float sinceSpawn = piece.Elapsed - piece.DelaySeconds;
                if (sinceSpawn < 0f)
                {
                    continue; // still waiting on its own stagger
                }

                float t = piece.FallSeconds > 0f ? sinceSpawn / piece.FallSeconds : 1f;
                if (t >= 1f)
                {
                    Release(piece);
                    _active.RemoveAt(i);
                    continue;
                }

                piece.Element.style.display = DisplayStyle.Flex;

                float y = SpawnY + (FallEndY - SpawnY) * t;
                float sway = piece.SwayAmplitude * Mathf.Sin(2f * Mathf.PI * SwayFrequencyHz * sinceSpawn);
                float x = piece.XNormalized + sway;

                float opacity = 1f;
                float fadeStart = 1f - FadeSeconds / piece.FallSeconds;
                if (t > fadeStart)
                {
                    float fadeT = Easing.Clamp01((t - fadeStart) / (1f - fadeStart));
                    opacity = 1f - fadeT;
                }

                piece.Element.style.left = new Length(x * 100f, LengthUnit.Percent);
                piece.Element.style.top = new Length(y * 100f, LengthUnit.Percent);
                piece.Element.style.opacity = opacity;
            }
        }

        public void Clear()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Release(_active[i]);
                _active.RemoveAt(i);
            }
        }

        private void Release(ActivePiece piece)
        {
            piece.Element.style.display = DisplayStyle.None;
            _pool.Release(piece.Element);
            piece.Element = null;
            _wrapperPool.Push(piece);
        }
    }
}
