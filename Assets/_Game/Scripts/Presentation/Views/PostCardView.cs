using Game.Presentation.Pooling;
using Game.Presentation.Util;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Pooled feed row: topic thumb + title + caption/live-badge+progress + like
    /// count (Phase 3 design system). Re-bound on reuse rather than recreated, so
    /// steady-state scrolling produces no GC.
    ///
    /// Data-flag resolutions (Phase 3, see report): the design's sample titles
    /// ("Speedrun Fails #3") and "Platform · Nh ago" captions aren't backed by
    /// PostCardViewModel (no post-title or platform/timestamp field) — title binds
    /// to the real TopicName, caption shows "Published" once complete (real
    /// IsComplete data) instead of an invented age string. Per-post "+N followers"
    /// line is dropped — no such field on PostCardViewModel. Hearts always use the
    /// single app accent color (design: "no separate heart-red"), not
    /// vm.AccentColor.
    /// </summary>
    public sealed class PostCardView
    {
        public VisualElement Root { get; }

        private const int TotalDays = 14;

        private readonly VisualElement _iconGlyph;
        private readonly Label _topicLabel;
        private readonly Label _captionLabel;
        private readonly Label _likesLabel;
        private readonly VisualElement _heartOverlay;
        private readonly VisualElement _trendRow;
        private readonly Label _trendLabel;
        private readonly VisualElement _boostRow;
        private readonly Label _boostLabel;
        private readonly VisualElement _hypeRow;
        private readonly Label _hypeLabel;
        private readonly HeartBurstPool _heartPool;

        private AnimatedCounter _likesCounter;
        private PostCardViewModel _vm;

        public PostCardView(VisualElement root, HeartBurstPool heartPool)
        {
            Root = root;
            _heartPool = heartPool;

            _iconGlyph = root.Q<VisualElement>("topic-icon-glyph");
            _topicLabel = root.Q<Label>("topic-name");
            _captionLabel = root.Q<Label>("caption-label");
            _likesLabel = root.Q<Label>("likes-count");
            _heartOverlay = root.Q<VisualElement>("heart-overlay");
            _trendRow = root.Q<VisualElement>("trend-row");
            _trendLabel = root.Q<Label>("trend-label");
            _boostRow = root.Q<VisualElement>("boost-row");
            _boostLabel = root.Q<Label>("boost-label");
            _hypeRow = root.Q<VisualElement>("hype-row");
            _hypeLabel = root.Q<Label>("hype-label");
        }

        public void Bind(PostCardViewModel vm, float tickDuration)
        {
            Unbind();
            _vm = vm;

            _iconGlyph.style.backgroundImage = vm.TopicIcon != null ? new StyleBackground(vm.TopicIcon) : (StyleBackground)StyleKeyword.Null;
            _topicLabel.text = vm.TopicName;
            _captionLabel.text = vm.IsComplete ? "Published" : ShellChipText.DayLabel(vm.DayIndex, TotalDays);

            Root.EnableInClassList("post-row--live", !vm.IsComplete);

            // SPEC-trends.md §5.3: a permanent property of the post, set once here —
            // no subscription, no Unbind handling. Explicit display toggle both ways
            // because the row is pooled and reused across posts.
            if (vm.WasOnTrend)
            {
                _trendLabel.text = $"+{NumberFormatter.FormatCount(vm.TrendBonusLikes)} from trend";
                _trendRow.style.display = DisplayStyle.Flex;
            }
            else
            {
                _trendRow.style.display = DisplayStyle.None;
            }

            // SPEC-events.md §8.5: set once here, no subscription — a permanent property
            // of the post (BoostBonusPercent locked at publish), row toggled explicitly
            // both ways because the row is pooled and reused across posts.
            if (vm.BoostBonusPercent != 0)
            {
                double multiplier = 1.0 + vm.BoostBonusPercent / 100.0;
                _boostLabel.text = $"×{multiplier:0.00} BOOST";
                _boostRow.style.display = DisplayStyle.Flex;
            }
            else
            {
                _boostRow.style.display = DisplayStyle.None;
            }

            // SPEC-content-mastery.md §4.3: a permanent property of the post, set once
            // here — no subscription, explicit display toggle both ways (pooled row).
            Root.EnableInClassList("post-row--hyped", vm.WasHyped);
            if (vm.WasHyped)
            {
                _hypeLabel.text = $"+{NumberFormatter.FormatCount(vm.HypeBonusLikes)} from hype";
                _hypeRow.style.display = DisplayStyle.Flex;
            }
            else
            {
                _hypeRow.style.display = DisplayStyle.None;
            }

            _likesCounter = new AnimatedCounter(_likesLabel, _likesLabel, tickDuration);
            _likesCounter.SetImmediate(vm.LikesSoFar);

            vm.LikesTicked += OnLikesTicked;
            vm.LikesSoFarChanged += OnLikesSoFarChanged;
            vm.DayAdvanced += OnDayAdvanced;
            vm.Completed += OnCompleted;
        }

        public void Unbind()
        {
            if (_vm == null) return;
            _vm.LikesTicked -= OnLikesTicked;
            _vm.LikesSoFarChanged -= OnLikesSoFarChanged;
            _vm.DayAdvanced -= OnDayAdvanced;
            _vm.Completed -= OnCompleted;
            _vm = null;
        }

        public void Tick(float deltaTime)
        {
            _likesCounter?.Tick(deltaTime);
        }

        private void OnLikesTicked(int likesThisTick)
        {
            if (likesThisTick <= 0 || _vm == null) return;
            // Offsets x5 (defect 1 revision) to match the post-row's new 5x scale.
            float x = _heartOverlay.resolvedStyle.width > 0f ? _heartOverlay.resolvedStyle.width - 100f : 200f;
            _heartPool.Spawn(_heartOverlay, new Vector2(x, 40f));
        }

        private void OnLikesSoFarChanged()
        {
            _likesCounter.SetTarget(_vm.LikesSoFar, pulse: false);
        }

        private void OnDayAdvanced()
        {
            _captionLabel.text = ShellChipText.DayLabel(_vm.DayIndex, TotalDays);
        }

        private void OnCompleted()
        {
            Root.RemoveFromClassList("post-row--live");
            _captionLabel.text = "Published";
        }
    }
}
