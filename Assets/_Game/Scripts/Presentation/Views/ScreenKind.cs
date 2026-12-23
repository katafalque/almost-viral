namespace Game.Presentation.Views
{
    public enum ScreenKind
    {
        Home,
        TopicSelect,
        Creating,
        ScorePreview,

        /// <summary>SPEC-title-screen.md §1.3: appended last so no existing member shifts
        /// (AmbientStateMachineTests uses named members only, unaffected).</summary>
        Title,

        /// <summary>SPEC-shop-room.md §2.2: appended after Title for the same reason —
        /// no existing enum value shifts.</summary>
        Shop,

        /// <summary>SPEC-energy.md §4.3: appended last, same Title/Shop precedent. Every
        /// per-screen view's SetVisible(false) fires for this kind — the sleep sequence
        /// shows nothing but the room diorama (character walking to / sleeping on the
        /// bed) and the HUD bar underneath it.</summary>
        Sleep,

        /// <summary>SPEC-ui-layout-v2.md §2: appended after Sleep, same no-existing-member-shifts
        /// precedent (AmbientStateMachineTests uses named members only). The former
        /// HomeScreen — full-height feed of posts, now its own tab.</summary>
        Feed,

        /// <summary>SPEC-ui-layout-v2.md §2/§9: appended last. Profile tab v1 (stats +
        /// milestone placeholder grid).</summary>
        Profile,

        /// <summary>SPEC-content-identity.md §6: appended last, same no-existing-member-
        /// shifts precedent. First-run handle-set screen, shown before any facade
        /// exists — reuses ShellMode.Title (no top bar, no nav, no room, no ambient).</summary>
        Username,

        /// <summary>SPEC-content-creation.md §10 (FLAG F-C10): appended last, same
        /// no-existing-member-shifts precedent. The 3-stage creation flow's screens --
        /// flow states/views land in Phase 4; TopicSelect/Creating stay in the enum,
        /// orphaned once Phase 4 retires their flow states.</summary>
        Concept,
        Production,
        Polish,
    }
}
