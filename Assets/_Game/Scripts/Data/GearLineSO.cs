using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>A gear line (e.g. "ringlight") ordered tier 1..n. See SPEC-money-gear.md §4.1.</summary>
    [CreateAssetMenu(menuName = "Influence/Gear Line", fileName = "GearLine")]
    public sealed class GearLineSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;

        [Tooltip("One of: slot_ringlight, slot_desk_pc, slot_desk_mic, slot_tripod. Anchor wiring is item 4's problem.")]
        [SerializeField] private string _roomSlotId;

        [SerializeField] private string _stockPropSpriteId;
        [SerializeField] private Sprite _stockPropSprite;

        [Tooltip("DEAD (room v2): superseded by PropSlotSO's centre-bottom 645x560 anchor " +
                 "(SPEC-room-v2.md F6 — kept unread, no field removal).")]
        [SerializeField] private Vector2Int _stockPropAnchorRoomPx;

        [Tooltip("DEAD (room v2): superseded by PropSlotSO._sortOrder (SPEC-room-v2.md F6 " +
                 "— kept unread, no field removal).")]
        [SerializeField] private int _roomPaintOrder;

        [SerializeField] private List<GearSO> _tiers = new List<GearSO>();

        public string Id => _id;
        public string DisplayName => _displayName;
        public string RoomSlotId => _roomSlotId;
        public string StockPropSpriteId => _stockPropSpriteId;
        public Sprite StockPropSprite => _stockPropSprite;
        public Vector2Int StockPropAnchorRoomPx => _stockPropAnchorRoomPx;
        public int RoomPaintOrder => _roomPaintOrder;
        public IReadOnlyList<GearSO> Tiers => _tiers;
    }
}
