namespace Game.Presentation.ViewModels
{
    /// <summary>One of the 3 Polish cards (2 drawn opportunities + the always-last skip
    /// card). SPEC-content-creation.md §10: "Card body copy states its deltas
    /// literally" -- BodyText already carries that from the OpportunityCardSO asset,
    /// no extra formatting needed here.</summary>
    public sealed class PolishCardVM
    {
        public int Index { get; }
        public string Title { get; }
        public string BodyText { get; }
        public bool IsSkip { get; }

        public PolishCardVM(int index, string title, string bodyText, bool isSkip)
        {
            Index = index;
            Title = title;
            BodyText = bodyText;
            IsSkip = isSkip;
        }
    }
}
