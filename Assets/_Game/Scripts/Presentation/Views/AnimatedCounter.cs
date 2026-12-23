using System;
using Game.Presentation.Util;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Drives a Label's displayed integer via an ease-out tween toward a target value,
    /// with an optional scale pulse when the target changes. SPEC §6.4 juice minimums:
    /// follower counter counts up over 0.4s with ease-out + scale pulse on delta; feed
    /// like counters lerp continuously between sim ticks (display only — the simulated
    /// value itself only ever changes on a tick). Zero per-frame allocations: Tick()
    /// only touches Label.text when the rounded displayed value actually changes.
    /// </summary>
    public sealed class AnimatedCounter
    {
        private const float PulseDuration = 0.25f;
        private const float PulseScale = 1.18f;

        private readonly Label _label;
        private readonly VisualElement _pulseTarget;
        private readonly float _duration;
        private readonly Func<long, string> _formatter;

        private double _displayValue;
        private double _fromValue;
        private double _targetValue;
        private float _elapsed;
        private long _lastShown = long.MinValue;
        private float _pulseElapsed = -1f;

        public AnimatedCounter(Label label, VisualElement pulseTarget, float duration, Func<long, string> formatter = null)
        {
            _label = label;
            _pulseTarget = pulseTarget ?? label;
            _duration = Math.Max(0.0001f, duration);
            _formatter = formatter ?? NumberFormatter.FormatCount;
        }

        public void SetImmediate(double value)
        {
            _displayValue = _fromValue = _targetValue = value;
            _elapsed = _duration;
            _lastShown = long.MinValue;
            RefreshLabelIfChanged();
        }

        public void SetTarget(double value, bool pulse)
        {
            _fromValue = _displayValue;
            _targetValue = value;
            _elapsed = 0f;
            if (pulse) _pulseElapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (_elapsed < _duration)
            {
                _elapsed += deltaTime;
                float t = Easing.Clamp01(_elapsed / _duration);
                float eased = Easing.EaseOutCubic(t);
                _displayValue = _fromValue + (_targetValue - _fromValue) * eased;
                RefreshLabelIfChanged();
            }
            else if (_displayValue != _targetValue)
            {
                _displayValue = _targetValue;
                RefreshLabelIfChanged();
            }

            if (_pulseElapsed >= 0f)
            {
                _pulseElapsed += deltaTime;
                float t = Easing.Clamp01(_pulseElapsed / PulseDuration);
                float s = t < 0.5f
                    ? Mathf.Lerp(1f, PulseScale, t / 0.5f)
                    : Mathf.Lerp(PulseScale, 1f, (t - 0.5f) / 0.5f);
                _pulseTarget.style.scale = new StyleScale(new Scale(new Vector3(s, s, 1f)));
                if (t >= 1f) _pulseElapsed = -1f;
            }
        }

        private void RefreshLabelIfChanged()
        {
            long rounded = (long)Math.Round(_displayValue, MidpointRounding.AwayFromZero);
            if (rounded == _lastShown) return;
            _lastShown = rounded;
            _label.text = _formatter(rounded);
        }
    }
}
