using System.Collections.Generic;

namespace Game.Presentation.Room
{
    /// <summary>One per-tier anchor/sort override, mirrored from
    /// <c>TierPlacement</c> (Game.Data) into pure-testable form (SPEC-room-v2.md §4.7).</summary>
    public readonly struct TierPlacementData
    {
        public readonly int Tier;
        public readonly float AnchorX;
        public readonly float AnchorY;
        public readonly int SortOrder;

        public TierPlacementData(int tier, float anchorX, float anchorY, int sortOrder)
        {
            Tier = tier;
            AnchorX = anchorX;
            AnchorY = anchorY;
            SortOrder = sortOrder;
        }
    }

    /// <summary>Resolved placement for one gear slot (SPEC-room-v2.md §4.7).
    /// <c>TierIndex</c> −1 = stock sprite; otherwise index into GearLineSO.Tiers.</summary>
    public readonly struct SlotPlacement
    {
        public readonly bool Visible;
        public readonly int TierIndex;
        public readonly float AnchorX;
        public readonly float AnchorY;
        public readonly int SortOrder;

        public SlotPlacement(bool visible, int tierIndex, float anchorX, float anchorY, int sortOrder)
        {
            Visible = visible;
            TierIndex = tierIndex;
            AnchorX = anchorX;
            AnchorY = anchorY;
            SortOrder = sortOrder;
        }
    }

    /// <summary>
    /// Pure gear-slot resolver (SPEC-room-v2.md §4.7): mirrors and reuses the
    /// already-tested <see cref="RoomPropSelection.SpriteIdForTier"/> clamp contract —
    /// ownedTier ≤ 0 (or no tiers authored) ⇒ stock (TierIndex −1, visible only when a
    /// stock sprite exists); otherwise clamp to the last tier. Anchor/sort come from the
    /// matching per-tier override for the EFFECTIVE tier when one exists, else the
    /// slot's own.
    /// </summary>
    public static class RoomSlotPlacement
    {
        public static SlotPlacement Resolve(int ownedTier, int tierCount, bool hasStock,
                                            float slotAnchorX, float slotAnchorY, int slotSortOrder,
                                            IReadOnlyList<TierPlacementData> overrides)
        {
            int tierIndex;
            bool visible;
            if (ownedTier <= 0 || tierCount <= 0)
            {
                tierIndex = -1;
                visible = hasStock;
            }
            else
            {
                tierIndex = (ownedTier < tierCount ? ownedTier : tierCount) - 1;
                visible = true;
            }

            float anchorX = slotAnchorX;
            float anchorY = slotAnchorY;
            int sortOrder = slotSortOrder;

            if (tierIndex >= 0 && overrides != null)
            {
                int effectiveTier = tierIndex + 1;
                for (int i = 0; i < overrides.Count; i++)
                {
                    if (overrides[i].Tier != effectiveTier) continue;
                    anchorX = overrides[i].AnchorX;
                    anchorY = overrides[i].AnchorY;
                    sortOrder = overrides[i].SortOrder;
                    break;
                }
            }

            return new SlotPlacement(visible, tierIndex, anchorX, anchorY, sortOrder);
        }
    }
}
