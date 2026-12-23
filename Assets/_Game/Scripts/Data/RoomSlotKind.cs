namespace Game.Data
{
    /// <summary>What drives a room-v2 prop slot's sprite (SPEC-room-v2.md §4.1).</summary>
    public enum RoomSlotKind
    {
        /// <summary>Fixed sprite, visible from start (furniture/decor).</summary>
        Static = 0,

        /// <summary>Sprite resolved from a GearLineSO's stock/tier sprites by owned tier.</summary>
        Gear = 1,

        /// <summary>Sprite from a MilestoneSO's decor sprite, shown once claimed.</summary>
        MilestoneDecor = 2,
    }
}
