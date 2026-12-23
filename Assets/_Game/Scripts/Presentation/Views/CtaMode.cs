namespace Game.Presentation.Views
{
    /// <summary>SPEC-energy.md §2.2/§4.1: Home's single CTA morphs between these two —
    /// never a forced auto-sleep (F2, spec §14).</summary>
    public enum CtaMode
    {
        Create,
        Rest,
    }
}
