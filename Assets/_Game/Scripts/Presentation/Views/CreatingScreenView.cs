using System;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// "Live post" screen (Phase 2 §3 design), wired to the existing filming/editing
    /// creation beat. CreatingViewModel only carries TopicName/Pose/Progress — no
    /// day count, like counter, or follower-gain field exists at this pre-publish
    /// stage (those belong to a published ContentPiece / PostCardViewModel), so the
    /// design's day-chip/heart-counter/gain-line slots are dropped rather than
    /// fabricated; the badge and footer instead show the real Pose and Progress.
    /// No room/character viewport on this screen (design: "no 3D camera — the
    /// player is looking at their phone inside the phone").
    ///
    /// Skip -&gt; Back: no skip-publishing action exists in the sim, so the
    /// secondary button is relabeled "Back" and wired to the same Home transition
    /// TopicSelectScreenView's Cancel already uses (flow-only addition, no
    /// Game.Core/ViewModel change).
    /// </summary>
    public sealed class CreatingScreenView
    {
        private readonly VisualElement _root;
        private readonly VisualElement _mediaIcon;
        private readonly Label _poseBadgeLabel;
        private readonly VisualElement _progressFill;
        private readonly Label _flavorLabel;
        private readonly Button _backButton;

        public event Action BackClicked;

        public CreatingScreenView(VisualElement root)
        {
            _root = root;
            _mediaIcon = root.Q<VisualElement>("media-icon");
            _poseBadgeLabel = root.Q<Label>("pose-badge-label");
            _progressFill = root.Q<VisualElement>("progress-fill");
            _flavorLabel = root.Q<Label>("flavor-line");
            _backButton = root.Q<Button>("back-button");

            _backButton.clicked += () => BackClicked?.Invoke();
        }

        public void Bind(CreatingViewModel vm, Sprite topicIcon)
        {
            _mediaIcon.style.backgroundImage = topicIcon != null ? new StyleBackground(topicIcon) : (StyleBackground)StyleKeyword.Null;
            _flavorLabel.text = $"Making a {vm.TopicName} post...";
            Refresh(vm);
        }

        public void Refresh(CreatingViewModel vm)
        {
            _progressFill.style.width = Length.Percent(vm.Progress * 100f);
            _poseBadgeLabel.text = vm.Pose == CreatingPose.Editing ? "EDITING" : "FILMING";
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
