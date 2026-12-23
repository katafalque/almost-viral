using System;

namespace Game.Core
{
    /// <summary>SPEC-events.md §1.2: the two roll triggers, each firing at most one roll
    /// per occurrence.</summary>
    public enum EventTrigger
    {
        AfterPublish = 0,
        OnDayChange = 1,
    }

    /// <summary>SPEC-events.md §2.2: which trigger(s) an EventDef is eligible under.
    /// Bitwise so "Any" is a first-class value, not a magic sentinel.</summary>
    [Flags]
    public enum EventTriggerMask
    {
        None = 0,
        AfterPublish = 1,
        OnDayChange = 2,
        Any = AfterPublish | OnDayChange,
    }
}
