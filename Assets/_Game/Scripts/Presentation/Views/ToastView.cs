using System.Collections.Generic;
using Game.Presentation.Util;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>SPEC-content-mastery.md §8: lightweight non-blocking toast pill for
    /// tier-up / specialization-change / off-spec-churn / pivot-announced moments —
    /// see Toast.uss's header for why this is a new, deliberately minimal overlay
    /// rather than reusing MilestoneCardView's blocking scrim+sheet. Reuses
    /// MilestoneCardView/SummaryCardView's own slide-in curve (scale 0.92-&gt;1.0,
    /// opacity 0-&gt;1, Easing.EaseOutCubic) verbatim — the project's one shipped
    /// "card appears" motion — rather than inventing a new one. FIFO-queued so a
    /// tier-up and a churn on the same publish don't clobber each other.</summary>
    public sealed class ToastView
    {
        private const float SlideDuration = 0.28f; // MilestoneCardView.SlideDuration precedent
        private const float HoldSeconds = 2.4f;

        /// <summary>SPEC-economy-time.md §5.5: the day-summary toast holds longer --
        /// there's more to read (4 lines vs 1).</summary>
        private const float SummaryHoldSeconds = 4.0f;
        private const float FadeOutSeconds = 0.35f;

        private const string SummaryClass = "toast-pill--summary";

        private enum Phase { Idle, SlideIn, Hold, FadeOut }

        private readonly VisualElement _root;
        private readonly VisualElement _pill;
        private readonly Label _label;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 4 (carried forward from P2b
        /// deviation 7): the day-summary toast's "DAY {n}" 0.4s pop beat. Hidden for
        /// every non-summary (tier-up/churn/pivot) toast.</summary>
        private readonly VisualElement _dayHeader;
        private readonly Label _dayTokenLabel;
        private readonly Label _dayRestLabel;
        private const float DayTokenPopDuration = 0.40f; // CelebrationMotion.TitlePopScale's own [0,1] domain
        private float _dayTokenPopElapsed = -1f;

        private readonly Queue<(string Text, bool IsSummary, string DayToken)> _pending = new Queue<(string, bool, string)>();
        private Phase _phase = Phase.Idle;
        private float _elapsed;
        private bool _currentIsSummary;

        public ToastView(VisualElement root)
        {
            _root = root;
            _pill = root.Q<VisualElement>("toast-pill");
            _label = root.Q<Label>("toast-label");
            _dayHeader = root.Q<VisualElement>("toast-day-header");
            _dayTokenLabel = root.Q<Label>("toast-day-label");
            _dayRestLabel = root.Q<Label>("toast-day-rest-label");
            _root.style.display = DisplayStyle.None;
        }

        /// <summary>SPEC-economy-time.md §5.5: isSummary applies .toast-pill--summary
        /// (wraps text, wider max-width) and holds 4.0s instead of 2.4s. dayToken is
        /// non-null only for the day-summary toast (PLAN-economy-pacing-v2 Phase 4 item
        /// 4): when set, text is everything AFTER the token (" WRAPPED" + the 2-4 body
        /// lines, exactly DaySummaryFormatter.FormatBodyAfterDayToken's shape) and the
        /// token itself renders in its own label, popped on arrival.</summary>
        public void Show(string text, bool isSummary = false, string dayToken = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            _pending.Enqueue((text, isSummary, dayToken));
            if (_phase == Phase.Idle) StartNext();
        }

        private void StartNext()
        {
            if (_pending.Count == 0)
            {
                _phase = Phase.Idle;
                _root.style.display = DisplayStyle.None;
                return;
            }

            (string text, bool isSummary, string dayToken) = _pending.Dequeue();

            if (!string.IsNullOrEmpty(dayToken))
            {
                // text is " WRAPPED\n<body...>" (FormatBodyAfterDayToken's shape) --
                // the first line joins the popped day-token label inline, the rest
                // stays in the existing multi-line body label.
                int newline = text.IndexOf('\n');
                _dayRestLabel.text = newline >= 0 ? text.Substring(0, newline) : text;
                _label.text = newline >= 0 ? text.Substring(newline + 1) : "";
                _dayTokenLabel.text = dayToken;
                _dayHeader.style.display = DisplayStyle.Flex;
                _dayTokenPopElapsed = 0f;
                _dayTokenLabel.style.scale = new StyleScale(new Scale(new Vector3(0.01f, 0.01f, 1f)));
            }
            else
            {
                _label.text = text;
                _dayHeader.style.display = DisplayStyle.None;
                _dayTokenPopElapsed = -1f;
            }

            _currentIsSummary = isSummary;
            _pill.EnableInClassList(SummaryClass, isSummary);
            _phase = Phase.SlideIn;
            _elapsed = 0f;
            _root.style.display = DisplayStyle.Flex;
            ApplySlide(0f);
        }

        public void Tick(float deltaTime)
        {
            TickDayTokenPop(deltaTime);

            if (_phase == Phase.Idle) return;

            _elapsed += deltaTime;
            switch (_phase)
            {
                case Phase.SlideIn:
                    if (_elapsed >= SlideDuration)
                    {
                        ApplySlide(1f);
                        _phase = Phase.Hold;
                        _elapsed = 0f;
                        return;
                    }
                    ApplySlide(Easing.Clamp01(_elapsed / SlideDuration));
                    break;

                case Phase.Hold:
                    float hold = _currentIsSummary ? SummaryHoldSeconds : HoldSeconds;
                    if (_elapsed >= hold)
                    {
                        _phase = Phase.FadeOut;
                        _elapsed = 0f;
                    }
                    break;

                case Phase.FadeOut:
                    float f = Easing.Clamp01(_elapsed / FadeOutSeconds);
                    _pill.style.opacity = 1f - f;
                    if (_elapsed >= FadeOutSeconds) StartNext();
                    break;
            }
        }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 4: the "DAY {n}" token pops in
        /// (CelebrationMotion.TitlePopScale, the HudBarView clock-chip-pop precedent)
        /// over its own 0.4s window, independent of the pill's 0.28s slide-in.</summary>
        private void TickDayTokenPop(float deltaTime)
        {
            if (_dayTokenPopElapsed < 0f) return;

            _dayTokenPopElapsed += deltaTime;
            if (_dayTokenPopElapsed >= DayTokenPopDuration)
            {
                _dayTokenPopElapsed = -1f;
                _dayTokenLabel.style.scale = new StyleScale(new Scale(Vector3.one));
                return;
            }

            float t = Easing.Clamp01(_dayTokenPopElapsed / DayTokenPopDuration);
            float scale = CelebrationMotion.TitlePopScale(t);
            _dayTokenLabel.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
        }

        private void ApplySlide(float t)
        {
            float eased = Easing.EaseOutCubic(t);
            float scale = 0.92f + 0.08f * eased;
            _pill.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
            _pill.style.opacity = eased;
        }

#if UNITY_EDITOR
        public bool DebugIsShowing => _phase != Phase.Idle;
        public string DebugCurrentText => _label.text;

        /// <summary>Gate-evidence hook: a real tier-up/churn/pivot toast plays through
        /// this FIFO queue across real frames between async tool-call round-trips,
        /// which makes catching one mid-animation for a screenshot non-deterministic.
        /// This clears the queue and force-shows the given text at t=0 immediately, so
        /// a caller can pair it with EditorApplication.isPaused = true in the same
        /// script execution for a deterministic capture — always the exact production
        /// string, never fabricated copy.</summary>
        public void DebugShowImmediate(string text)
        {
            _pending.Clear();
            _label.text = text;
            _dayHeader.style.display = DisplayStyle.None;
            _dayTokenPopElapsed = -1f;
            _phase = Phase.SlideIn;
            _elapsed = 0f;
            _root.style.display = DisplayStyle.Flex;
            ApplySlide(0f);
        }

        /// <summary>Gate-evidence hook: same as <see cref="DebugShowImmediate"/> but for
        /// the day-summary toast's split day-token/body layout, with the token pop
        /// frozen at t=0.5 (mid-pop) so a single deterministic capture can prove the
        /// separate label exists and is populated, without racing a live 0.4s tween.</summary>
        public void DebugShowDaySummaryImmediate(string dayToken, string bodyAfterToken)
        {
            _pending.Clear();
            int newline = bodyAfterToken.IndexOf('\n');
            _dayRestLabel.text = newline >= 0 ? bodyAfterToken.Substring(0, newline) : bodyAfterToken;
            _label.text = newline >= 0 ? bodyAfterToken.Substring(newline + 1) : "";
            _dayTokenLabel.text = dayToken;
            _dayHeader.style.display = DisplayStyle.Flex;
            float scale = CelebrationMotion.TitlePopScale(0.5f);
            _dayTokenLabel.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
            _dayTokenPopElapsed = -1f;
            _pill.EnableInClassList(SummaryClass, true);
            _phase = Phase.SlideIn;
            _elapsed = 0f;
            _root.style.display = DisplayStyle.Flex;
            ApplySlide(0f);
        }
#endif
    }
}
