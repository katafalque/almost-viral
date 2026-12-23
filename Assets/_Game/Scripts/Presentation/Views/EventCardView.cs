using System;
using System.Collections.Generic;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>SPEC-events.md §8: overlay on the SummaryCardView shell (no ScreenKind).
    /// 1..3 choice buttons built dynamically per Show(); scrim tap resolves the
    /// event's passive choice (Skipped) UNLESS the result is already showing, in which
    /// case any tap dismisses immediately. Auto-dismisses after ResultHoldSeconds.
    /// Every non-interactive child is picking-mode Ignore (S2.4b lesson); every Q&lt;&gt;
    /// scoped to the card root (two "scrim" elements already exist in this project —
    /// TopicSelect's and Shop's — this is a THIRD, so every query below is scoped).</summary>
    public sealed class EventCardView
    {
        private const float ResultHoldSeconds = 1.4f;

        private readonly VisualElement _overlay;
        private readonly VisualElement _scrim;
        private readonly VisualElement _card;
        private readonly VisualElement _portrait;
        private readonly VisualElement _avatarGlyph;
        private readonly Label _fromLabel;
        private readonly Label _kindLabel;
        private readonly Label _bodyLabel;
        private readonly VisualElement _choicesRoot;
        private readonly VisualElement _resultRoot;

        private float _resultElapsed = -1f;

        public bool IsShowing { get; private set; }

        public event Action<int> ChoicePicked;
        public event Action Skipped;
        public event Action Dismissed;

        public EventCardView(VisualElement root)
        {
            _overlay = root.Q<VisualElement>("event-overlay");
            _scrim = root.Q<VisualElement>("event-scrim");
            _card = root.Q<VisualElement>("event-card");
            _portrait = _card.Q<VisualElement>("event-card__portrait");
            _avatarGlyph = _card.Q<VisualElement>("event-card__avatar-glyph");
            _fromLabel = _card.Q<Label>("event-card__from");
            _kindLabel = _card.Q<Label>("event-card__kind-label");
            _bodyLabel = _card.Q<Label>("event-card__body");
            _choicesRoot = _card.Q<VisualElement>("event-card__choices");
            _resultRoot = _card.Q<VisualElement>("event-card__result");

            _scrim.RegisterCallback<ClickEvent>(_ =>
            {
                if (_resultRoot.style.display == DisplayStyle.Flex) DismissNow();
                else Skipped?.Invoke();
            });

            _overlay.style.display = DisplayStyle.None;
        }

        public void Show(EventCardViewModel vm)
        {
            _fromLabel.text = vm.FromName;
            _kindLabel.text = vm.KindLabel;
            _bodyLabel.text = vm.BodyText;
            _portrait.style.backgroundColor = vm.AvatarTint;
            if (vm.AvatarIcon != null)
            {
                _avatarGlyph.style.backgroundImage = new StyleBackground(vm.AvatarIcon);
            }

            _choicesRoot.Clear();
            for (int i = 0; i < vm.ChoiceLabels.Count; i++)
            {
                int choiceIndex = i;
                Button btn = BuildChoiceButton(vm.ChoiceLabels[i]);
                btn.clicked += () => ChoicePicked?.Invoke(choiceIndex);
                _choicesRoot.Add(btn);
            }

            _choicesRoot.style.display = DisplayStyle.Flex;
            _resultRoot.Clear();
            _resultRoot.style.display = DisplayStyle.None;
            _resultElapsed = -1f;

            _overlay.style.display = DisplayStyle.Flex;
            IsShowing = true;
        }

        private static Button BuildChoiceButton(string label)
        {
            var btn = new Button { pickingMode = PickingMode.Position };
            btn.AddToClassList("btn-hit");
            btn.AddToClassList("event-card__choice");

            var inner = new VisualElement { pickingMode = PickingMode.Ignore };
            inner.AddToClassList("btn");
            inner.AddToClassList("btn-secondary");

            var lbl = new Label(label) { pickingMode = PickingMode.Ignore };
            lbl.AddToClassList("btn__label");

            inner.Add(lbl);
            btn.Add(inner);
            return btn;
        }

        /// <summary>SPEC-events.md §8.3: fixed-order rows (already built by
        /// EventCardViewModel.BuildResultRows), choices hidden, result faded in.</summary>
        public void ShowResult(IReadOnlyList<string> lines)
        {
            _choicesRoot.style.display = DisplayStyle.None;
            _resultRoot.Clear();
            foreach (string line in lines)
            {
                var lbl = new Label(line) { pickingMode = PickingMode.Ignore };
                lbl.AddToClassList("event-card__result-row");
                _resultRoot.Add(lbl);
            }
            _resultRoot.style.display = DisplayStyle.Flex;
            _resultElapsed = 0f;
        }

        public void Hide()
        {
            _overlay.style.display = DisplayStyle.None;
            IsShowing = false;
            _resultElapsed = -1f;
        }

        private void DismissNow()
        {
            Hide();
            Dismissed?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            if (_resultElapsed < 0f) return;

            _resultElapsed += deltaTime;
            if (_resultElapsed >= ResultHoldSeconds)
            {
                DismissNow();
            }
        }
    }
}
