using System;
using Game.Presentation.ViewModels;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Stage 3 of the 3-stage creation flow (SPEC-content-creation.md §10): 3 cards
    /// (2 drawn opportunities + the always-last, visually plainer skip card) rendered
    /// live inside frame_opportunity_card.png's 9-slice. Tapping a card fires
    /// CardPicked directly -- Polish has no separate commit button (matches
    /// CreationSession.Commit()'s own contract: TryChooseCard then
    /// CommitCreationStage).
    /// </summary>
    public sealed class PolishScreenView
    {
        private readonly VisualElement _root;
        private readonly VisualElement _scrim;
        private readonly VisualElement _cardsContainer;
        private readonly Button _backButton;
        private readonly Label _costCaption;
        private readonly Label _costChipLabel;

        public event Action<int> CardPicked;
        public event Action BackClicked;

        public PolishScreenView(VisualElement root)
        {
            _root = root;
            _scrim = root.Q<VisualElement>("polish-scrim");
            _cardsContainer = root.Q<VisualElement>("polish-cards");
            _backButton = root.Q<Button>("back-button");
            _costCaption = root.Q<Label>("polish-cost-caption");
            _costChipLabel = root.Q<Label>("stage-cost-label");

            _backButton.clicked += () => BackClicked?.Invoke();
            _scrim.RegisterCallback<ClickEvent>(_ => BackClicked?.Invoke());
        }

        public void Bind(PolishViewModel vm)
        {
            _cardsContainer.Clear();

            foreach (PolishCardVM card in vm.Cards)
            {
                var box = new VisualElement();
                box.AddToClassList("polish-card");
                box.EnableInClassList("polish-card--skip", card.IsSkip);

                var title = new Label(card.Title);
                title.AddToClassList("polish-card__title");
                title.pickingMode = PickingMode.Ignore;
                box.Add(title);

                var body = new Label(card.BodyText);
                body.AddToClassList("polish-card__body");
                body.pickingMode = PickingMode.Ignore;
                box.Add(body);

                int index = card.Index;
                box.RegisterCallback<ClickEvent>(_ => CardPicked?.Invoke(index));

                _cardsContainer.Add(box);
            }
        }

        /// <summary>PLAN-room-hud-v2 Phase 4 item 2: Polish's stage commit is the card
        /// tap itself, so the stage's time cost is stated here in words
        /// (CreationStageLabels.PolishCostCaption via UIRootController).</summary>
        public void SetCostCaption(string text)
        {
            _costCaption.text = text;
        }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2: the running-cost chip, now
        /// frozen -- the budget tier is locked in from Production onward.</summary>
        public void SetCostChip(string text)
        {
            _costChipLabel.text = text;
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

#if UNITY_EDITOR
        public void DebugForceBack() => BackClicked?.Invoke();
#endif
    }
}
