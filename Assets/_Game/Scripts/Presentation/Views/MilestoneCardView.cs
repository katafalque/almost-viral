using System;
using System.Collections.Generic;
using Game.Presentation.Pooling;
using Game.Presentation.Util;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>SPEC-milestones.md §7.5: built on the EventCardView/SummaryCardView shell
    /// pattern (overlay -&gt; scrim -&gt; .sheet card). This is the FOURTH "scrim" element in
    /// the project (TopicSelect, Shop, EventCard) — named "milestone-scrim", and every
    /// Q&lt;&gt; below is scoped to the card root (S2.4b/S5.3b lesson). Dismissal is an
    /// explicit tap (button or scrim) only — deliberately does NOT auto-dismiss like
    /// EventCardView: this is the biggest moment in the game.
    ///
    /// The plaque pop (PlayMilestoneDecorFx) is NOT re-triggered from here: §7.6 wires
    /// it directly off SimulationFacade.MilestoneClaimed (UIRootController.
    /// BindFacadeEvents), which is also the only path that correctly pops EVERY plaque
    /// claimed in a multi-cross evaluation, not just the one this card celebrates.</summary>
    public sealed class MilestoneCardView
    {
        private const float SlideDuration = 0.28f; // SummaryCardView.ApplySlide verbatim
        private const float CashCountDelaySeconds = 0.28f;
        private const float CashCountDuration = 0.4f;

        private readonly VisualElement _overlay;
        private readonly VisualElement _scrim;
        private readonly VisualElement _card;
        private readonly VisualElement _icon;
        private readonly Label _headline;
        private readonly Label _titleRow;
        private readonly Label _flavor;
        private readonly Label _cashRow;
        private readonly Label _decorRow;
        private readonly Button _button;

        private readonly AnimatedCounter _cashCounter;
        private readonly ConfettiPool _confetti;

        private float _slideElapsed = SlideDuration;

        public bool IsShowing { get; private set; }

        public event Action Dismissed;

        public MilestoneCardView(VisualElement cardRoot, VisualElement confettiLayer, IReadOnlyList<Sprite> confettiSprites)
        {
            _overlay = cardRoot.Q<VisualElement>("milestone-overlay");
            _scrim = cardRoot.Q<VisualElement>("milestone-scrim");
            _card = cardRoot.Q<VisualElement>("milestone-card");
            _icon = _card.Q<VisualElement>("milestone-card__icon");
            _headline = _card.Q<Label>("milestone-card__headline");
            _titleRow = _card.Q<Label>("milestone-card__title-row");
            _flavor = _card.Q<Label>("milestone-card__flavor");
            _cashRow = _card.Q<Label>("milestone-card__cash-row");
            _decorRow = _card.Q<Label>("milestone-card__decor-row");
            _button = _card.Q<Button>("milestone-card__button");

            _cashCounter = new AnimatedCounter(_cashRow, _cashRow, CashCountDuration, v => "$ +" + NumberFormatter.FormatCount(v));
            _confetti = new ConfettiPool(confettiLayer, confettiSprites);

            _button.clicked += DismissNow;
            _scrim.RegisterCallback<ClickEvent>(_ => DismissNow());

            _overlay.style.display = DisplayStyle.None;
        }

        public void Show(MilestoneCardViewModel vm)
        {
            _headline.text = vm.Headline;
            _titleRow.text = vm.TitleRowText;

            _flavor.text = vm.FlavorText ?? "";
            _flavor.style.display = string.IsNullOrEmpty(vm.FlavorText) ? DisplayStyle.None : DisplayStyle.Flex;

            if (vm.Icon != null)
            {
                _icon.style.backgroundImage = new StyleBackground(vm.Icon);
                _icon.style.display = DisplayStyle.Flex;
            }
            else
            {
                _icon.style.display = DisplayStyle.None;
            }

            bool hasCash = vm.CashBonus > 0;
            _cashRow.style.display = hasCash ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasCash)
            {
                _cashCounter.SetImmediate(0);
                long bonus = vm.CashBonus;
                _card.schedule.Execute(() => _cashCounter.SetTarget(bonus, pulse: false))
                    .StartingIn((long)(CashCountDelaySeconds * 1000));
            }

            _decorRow.style.display = vm.HasDecor ? DisplayStyle.Flex : DisplayStyle.None;

            _overlay.style.display = DisplayStyle.Flex;
            IsShowing = true;
            _slideElapsed = 0f;
            ApplySlide(0f);

            _confetti.Play((ulong)DateTime.Now.Ticks);
        }

        public void Hide()
        {
            _overlay.style.display = DisplayStyle.None;
            IsShowing = false;
            _confetti.Clear();
        }

        private void DismissNow()
        {
            Hide();
            Dismissed?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            _cashCounter.Tick(deltaTime);
            _confetti.Tick(deltaTime);

            if (_slideElapsed < SlideDuration)
            {
                _slideElapsed += deltaTime;
                ApplySlide(Easing.Clamp01(_slideElapsed / SlideDuration));
            }
        }

        /// <summary>SummaryCardView.ApplySlide verbatim (§7.5's own precedent).</summary>
        private void ApplySlide(float t)
        {
            float eased = Easing.EaseOutCubic(t);
            float scale = 0.92f + 0.08f * eased;
            _card.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
            _card.style.opacity = eased;
        }
    }
}
