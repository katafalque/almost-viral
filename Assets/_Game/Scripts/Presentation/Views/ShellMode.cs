namespace Game.Presentation.Views
{
    /// <summary>SPEC-ui-layout-v2.md §2: derived from <see cref="ScreenKind"/> via
    /// <see cref="NavPolicy.ModeFor"/> — the app-shell's chrome state, orthogonal to
    /// <see cref="AppTab"/> (which tab is "underneath" a modal/sleep).</summary>
    public enum ShellMode
    {
        Title,
        Tabs,
        Modal,
        Sleep,
    }
}
