namespace Game.Presentation.Views
{
    /// <summary>SPEC-ui-layout-v2.md §2: persistent "where the player is" — orthogonal
    /// to <see cref="ShellMode"/> (derived from <see cref="ScreenKind"/>). Owned by
    /// <see cref="TabRouter"/>.</summary>
    public enum AppTab
    {
        Home,
        Feed,
        Shop,
        Profile,
    }
}
