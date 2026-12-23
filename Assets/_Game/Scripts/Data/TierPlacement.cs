using System;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Per-gear-tier anchor/sort override for one room-v2 slot
    /// (SPEC-room-v2.md §4.2). Only phone_slot uses it today (t1 lives on the desk,
    /// t2 on the floor).</summary>
    [Serializable]
    public struct TierPlacement
    {
        [Tooltip("Gear tier this override applies to (>= 1).")]
        [SerializeField, Min(1)] private int _tier;

        [Tooltip("Centre-bottom anchor, 645x560 native canvas space.")]
        [SerializeField] private Vector2Int _anchorNativePx;

        [Tooltip("Overrides the slot's own sort order for this tier.")]
        [SerializeField] private int _sortOrder;

        public int Tier => _tier;
        public Vector2Int AnchorNativePx => _anchorNativePx;
        public int SortOrder => _sortOrder;

        public TierPlacement(int tier, Vector2Int anchorNativePx, int sortOrder)
        {
            _tier = tier;
            _anchorNativePx = anchorNativePx;
            _sortOrder = sortOrder;
        }
    }
}
