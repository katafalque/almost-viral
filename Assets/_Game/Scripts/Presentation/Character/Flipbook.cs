using System;
using System.Collections.Generic;
using Game.Data;

namespace Game.Presentation.Character
{
    /// <summary>
    /// Hard frame-swap accumulator (SPEC-pixel-pivot-phase4 §4.1) — no crossfade, ever.
    /// NO UnityEngine references (spec requirement): the presentation layer ticks this with a
    /// plain float delta and reads <see cref="FrameIndex"/> to pick a Sprite/background image.
    /// Internally the animation is a flattened list of (frameIndex, duration) "buckets" —
    /// PingPong appends the interior frames in reverse, and a non-zero loop delay appends one
    /// trailing bucket that holds the final frame. This lets Loop/PingPong/OneShot/loop-delay
    /// all share one bucket-scan resolver instead of four bespoke branches.
    /// </summary>
    public sealed class Flipbook
    {
        private readonly struct Bucket
        {
            public readonly int FrameIndex;
            public readonly float Duration;

            public Bucket(int frameIndex, float duration)
            {
                FrameIndex = frameIndex;
                Duration = duration;
            }
        }

        private readonly LoopMode _mode;
        private readonly List<Bucket> _buckets;
        private readonly float _cycleLengthSeconds;

        private float _accumulator;
        private int _frameIndex;
        private bool _isFinished;

        public Flipbook(IReadOnlyList<float> frameDurationsSeconds, LoopMode mode, float loopDelaySeconds = 0f)
        {
            _mode = mode;
            _buckets = BuildBuckets(frameDurationsSeconds, mode, loopDelaySeconds);

            float cycle = 0f;
            for (int i = 0; i < _buckets.Count; i++) cycle += _buckets[i].Duration;
            _cycleLengthSeconds = cycle;

            _frameIndex = _buckets.Count > 0 ? _buckets[0].FrameIndex : 0;
        }

        public int FrameIndex => _frameIndex;

        /// <summary>OneShot only — always false for Loop/PingPong.</summary>
        public bool IsFinished => _isFinished;

        public float CycleLengthSeconds => _cycleLengthSeconds;

        /// <summary>Fires when the resolved frame changes (FX triggers subscribe here). Fires at
        /// most once per Tick, even across a large delta that skips multiple frames.</summary>
        public event Action<int> FrameEntered;

        public void Reset()
        {
            _accumulator = 0f;
            _frameIndex = _buckets.Count > 0 ? _buckets[0].FrameIndex : 0;
            _isFinished = false;
        }

        public void Tick(float deltaSeconds)
        {
            if (_mode == LoopMode.OneShot && _isFinished) return;

            _accumulator += deltaSeconds;

            if (_mode == LoopMode.OneShot)
            {
                if (_accumulator >= _cycleLengthSeconds)
                {
                    _accumulator = _cycleLengthSeconds;
                    _isFinished = true;
                }
            }
            else if (_cycleLengthSeconds > 0f)
            {
                // Catch-up: a single large delta (app resume / editor hitch) still wraps to the
                // correct frame and fires FrameEntered exactly once for it — no FX spam.
                _accumulator %= _cycleLengthSeconds;
            }

            int resolved = ResolveFrameIndex(_accumulator);
            if (resolved != _frameIndex)
            {
                _frameIndex = resolved;
                FrameEntered?.Invoke(_frameIndex);
            }
        }

        private int ResolveFrameIndex(float accumulator)
        {
            float cursor = 0f;
            for (int i = 0; i < _buckets.Count; i++)
            {
                cursor += _buckets[i].Duration;
                if (accumulator < cursor || i == _buckets.Count - 1)
                {
                    return _buckets[i].FrameIndex;
                }
            }
            return 0;
        }

        private static List<Bucket> BuildBuckets(IReadOnlyList<float> durations, LoopMode mode, float loopDelaySeconds)
        {
            int frameCount = durations.Count;
            var buckets = new List<Bucket>(frameCount + 2);

            for (int i = 0; i < frameCount; i++)
            {
                buckets.Add(new Bucket(i, durations[i]));
            }

            if (mode == LoopMode.PingPong)
            {
                // 0,1,2,...,N-1,N-2,...,1 — endpoints never repeat; interior frames reuse their
                // own duration on the way back.
                for (int i = frameCount - 2; i >= 1; i--)
                {
                    buckets.Add(new Bucket(i, durations[i]));
                }
            }

            if (loopDelaySeconds > 0f && buckets.Count > 0)
            {
                int lastFrame = buckets[buckets.Count - 1].FrameIndex;
                buckets.Add(new Bucket(lastFrame, loopDelaySeconds));
            }

            return buckets;
        }
    }
}
