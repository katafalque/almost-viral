using System;

namespace Game.Core.Creation
{
    /// <summary>SPEC-content-creation.md §4.4. Bitwise so a card can require more than
    /// one condition simultaneously (AND semantics: all set bits must be present in the
    /// active mask at draw time). Always == 0 is trivially satisfied.</summary>
    [Flags]
    public enum OpportunityTrigger
    {
        Always = 0,
        RequiresTrend = 1,
        RequiresOffTrend = 2,
        RequiresHighEffort = 4,   // >= 80% of budget spent
        RequiresLowFreshness = 8, // F <= 4
    }
}
