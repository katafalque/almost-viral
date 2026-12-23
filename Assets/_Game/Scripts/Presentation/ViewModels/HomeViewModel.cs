using System;
using System.Collections.Generic;

namespace Game.Presentation.ViewModels
{
    /// <summary>Bound by HomeScreen: CTA availability and the live feed. Character pose is owned
    /// by the shared ambient state machine (SPEC-pixel-pivot-phase4 §3) — not view-model state.</summary>
    public sealed class HomeViewModel
    {
        public bool CanCreate { get; private set; } = true;

        /// <summary>SPEC-events.md §8.5: 0 == neutral (badge hidden). Mirrors the trend
        /// chip's picker+preview placement — Home shows this above the CREATE CTA.</summary>
        public int NextPostReachBonusPercent { get; private set; }

        private readonly List<PostCardViewModel> _feed = new List<PostCardViewModel>();
        public IReadOnlyList<PostCardViewModel> Feed => _feed;

        /// <summary>SPEC-ui-layout-v2.md §7: the shell's "curve running" chip source —
        /// true while the newest incomplete post is still ticking. Additive; no existing
        /// member touched.</summary>
        public bool HasActiveCurve { get; private set; }
        public int ActiveCurveDayIndex { get; private set; }
        public int ActiveCurveTotalDays { get; private set; } = 14;

        public event Action<PostCardViewModel> PostAdded;
        public event Action<bool> CanCreateChanged;
        public event Action<int> NextPostReachBonusPercentChanged;
        public event Action ActiveCurveChanged;

        public void SetCanCreate(bool value)
        {
            if (CanCreate == value) return;
            CanCreate = value;
            CanCreateChanged?.Invoke(value);
        }

        public void SetNextPostReachBonusPercent(int percent)
        {
            if (NextPostReachBonusPercent == percent) return;
            NextPostReachBonusPercent = percent;
            NextPostReachBonusPercentChanged?.Invoke(percent);
        }

        public void AddPost(PostCardViewModel vm)
        {
            _feed.Insert(0, vm);
            PostAdded?.Invoke(vm);
        }

        /// <summary>SPEC-ui-layout-v2.md §7/§5.2: guarded — no event when nothing changed
        /// (mvvm-binding-system best practice). Driven by UIRootController.RefreshActiveCurve()
        /// at five call sites (publish, day-advance, complete, resync, and after a fresh
        /// AddPost).</summary>
        public void SetActiveCurve(bool running, int dayIndex, int totalDays)
        {
            if (HasActiveCurve == running && ActiveCurveDayIndex == dayIndex && ActiveCurveTotalDays == totalDays) return;
            HasActiveCurve = running;
            ActiveCurveDayIndex = dayIndex;
            ActiveCurveTotalDays = totalDays;
            ActiveCurveChanged?.Invoke();
        }
    }
}
