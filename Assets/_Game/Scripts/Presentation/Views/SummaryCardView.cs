using System;
using Game.Core;
using Game.Presentation.Util;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// "Welcome back" after offline/pause-resume catch-up (SPEC-economy-time.md §5.5:
    /// sleep no longer produces a summary — it is pure ambience). Body rows are built
    /// once and shown/hidden per-open (omitted when their quantity is zero); the
    /// number rows count up via the shared AnimatedCounter, staggered 80ms apart.
    /// Reuses the S2.4b-proven scrim-tap-dismiss pattern (TitleScreenView's confirm
    /// dialog / ShopScreenView).
    /// </summary>
    public sealed class SummaryCardView
    {
        private const float SlideDuration = 0.28f;
        private const long RowStaggerMs = 80L;

        private readonly VisualElement _overlay;
        private readonly VisualElement _scrim;
        private readonly VisualElement _card;
        private readonly Label _title;
        private readonly Label _subtitle;

        private readonly Label _likesRow;
        private readonly Label _cashRow;
        private readonly Label _followersRow;
        private readonly Label _postsRow;

        private readonly AnimatedCounter _likesCounter;
        private readonly AnimatedCounter _cashCounter;
        private readonly AnimatedCounter _followersCounter;
        private readonly AnimatedCounter _postsCounter;

        private readonly Button _button;

        private float _slideElapsed = SlideDuration;

        /// <summary>SPEC-events.md §8.4: additive — the event card's presentation gate
        /// checks this before showing over the summary card.</summary>
        public bool IsShowing { get; private set; }

        public event Action Dismissed;

        public SummaryCardView(VisualElement root)
        {
            _overlay = root.Q<VisualElement>("summary-overlay");
            _scrim = root.Q<VisualElement>("summary-scrim");
            _card = root.Q<VisualElement>("summary-card");
            _title = root.Q<Label>("summary-title");
            _subtitle = root.Q<Label>("summary-subtitle");

            VisualElement rows = root.Q<VisualElement>("summary-rows");
            _likesRow = MakeRow(rows, "summary-row-likes");
            _cashRow = MakeRow(rows, "summary-row-cash");
            _followersRow = MakeRow(rows, "summary-row-followers");
            _postsRow = MakeRow(rows, "summary-row-posts");

            _likesCounter = new AnimatedCounter(_likesRow, _likesRow, 0.4f, v => $"♥ +{v} likes");
            _cashCounter = new AnimatedCounter(_cashRow, _cashRow, 0.4f, v => "$ +" + NumberFormatter.FormatCount(v));
            _followersCounter = new AnimatedCounter(_followersRow, _followersRow, 0.4f, v => $"+{v} followers");
            _postsCounter = new AnimatedCounter(_postsRow, _postsRow, 0.4f, v => $"{v} post" + (v == 1 ? "" : "s") + " finished");

            _button = root.Q<Button>("summary-button");
            _button.clicked += () => Dismissed?.Invoke();
            _scrim.RegisterCallback<ClickEvent>(_ => Dismissed?.Invoke());

            _overlay.style.display = DisplayStyle.None;
        }

        private static Label MakeRow(VisualElement parent, string name)
        {
            var label = new Label { name = name };
            label.AddToClassList("summary-card__row");
            parent.Add(label);
            return label;
        }

        /// <summary>Shown only when summary.HasContent (spec §5.5) — callers must check
        /// before calling this.</summary>
        public void Show(string title, string subtitle, CatchUpSummary summary)
        {
            _title.text = title;
            _subtitle.text = subtitle ?? "";
            _subtitle.style.display = string.IsNullOrEmpty(subtitle) ? DisplayStyle.None : DisplayStyle.Flex;

            int shown = 0;
            shown += SetupRow(_likesRow, _likesCounter, summary.LikesGained, shown);
            shown += SetupRow(_cashRow, _cashCounter, summary.CashEarned, shown);
            shown += SetupRow(_followersRow, _followersCounter, summary.FollowersGained, shown);
            SetupRow(_postsRow, _postsCounter, summary.PostsCompleted, shown);

            _overlay.style.display = DisplayStyle.Flex;
            IsShowing = true;
            _slideElapsed = 0f;
            ApplySlide(0f);
        }

        private int SetupRow(Label row, AnimatedCounter counter, long value, int staggerIndex)
        {
            if (value == 0)
            {
                row.style.display = DisplayStyle.None;
                return 0;
            }

            row.style.display = DisplayStyle.Flex;
            counter.SetImmediate(0);
            long delayMs = staggerIndex * RowStaggerMs;
            row.schedule.Execute(() => counter.SetTarget(value, pulse: false)).StartingIn(delayMs);
            return 1;
        }

        public void Hide()
        {
            _overlay.style.display = DisplayStyle.None;
            IsShowing = false;
        }

        public void Tick(float deltaTime)
        {
            _likesCounter.Tick(deltaTime);
            _cashCounter.Tick(deltaTime);
            _followersCounter.Tick(deltaTime);
            _postsCounter.Tick(deltaTime);

            if (_slideElapsed < SlideDuration)
            {
                _slideElapsed += deltaTime;
                ApplySlide(Easing.Clamp01(_slideElapsed / SlideDuration));
            }
        }

        /// <summary>
        /// Deviation from the literal "slide-up" (spec §7): the card's own USS carries
        /// `translate: 0 -50%` for vertical centering (the title-dialog shell it
        /// reuses), and UI Toolkit's single Translate property can't combine that
        /// percentage with a per-frame pixel offset without duplicating the centering
        /// math here. Scale + opacity reads as the same "pop in" beat without fighting
        /// that transform — logged per juice-game-feel's "layered feedback" spirit
        /// rather than its literal mechanism.
        /// </summary>
        private void ApplySlide(float t)
        {
            float eased = Easing.EaseOutCubic(t);
            float scale = 0.92f + 0.08f * eased;
            _card.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
            _card.style.opacity = eased;
        }
    }
}
