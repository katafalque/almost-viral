using System.Collections.Generic;
using Game.Core.Creation;

namespace Game.Presentation.ViewModels
{
    /// <summary>SPEC-content-creation.md §10: 3 cards in a portrait column, skip card
    /// always last and visually plainer (View's own concern via PolishCardVM.IsSkip).</summary>
    public sealed class PolishViewModel
    {
        public IReadOnlyList<PolishCardVM> Cards { get; }

        public PolishViewModel(IReadOnlyList<PolishCardVM> cards)
        {
            Cards = cards;
        }

        public static PolishViewModel Build(CreationSession session)
        {
            var cards = new List<PolishCardVM>(session.Options.Count);
            for (int i = 0; i < session.Options.Count; i++)
            {
                OpportunityCardDef def = session.Options[i];
                cards.Add(new PolishCardVM(i, def.Title, def.BodyText, def.IsSkip));
            }
            return new PolishViewModel(cards);
        }
    }
}
