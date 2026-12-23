using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// One room-v2 prop slot (SPEC-room-v2.md §4.3): a centre-bottom anchor in the
    /// 645x560 native canvas plus an explicit §5 sort order. Static slots carry their
    /// own sprite; Gear/MilestoneDecor slots reference GearLineSO/MilestoneSO by id and
    /// are driven by the existing services. Supersedes the per-SO
    /// *AnchorRoomPx/paint-order fields (kept unread on those SOs — F6).
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Room/Prop Slot", fileName = "PropSlot")]
    public sealed class PropSlotSO : ScriptableObject
    {
        [Tooltip("snake_case, must match an anchors.json key (e.g. desk_slot).")]
        [SerializeField] private string _id;

        [SerializeField] private RoomSlotKind _kind = RoomSlotKind.Static;

        [Tooltip("Centre-bottom anchor, 645x560 native canvas. EXCEPTION: garland_rail " +
                 "is the room's single top-left anchor (ToPercentTopLeft semantics), " +
                 "exactly as anchors.json has it.")]
        [SerializeField] private Vector2Int _anchorNativePx;

        [Tooltip("SPEC-room-v2.md §5 sort layer; unique within the layout. The layout " +
                 "list is sorted ascending by this — paint order IS list order.")]
        [SerializeField] private int _sortOrder;

        [Tooltip("Static slots only.")]
        [SerializeField] private Sprite _staticSprite;

        [Tooltip("Gear slots only; matches GearLineSO._id.")]
        [SerializeField] private string _gearLineId;

        [Tooltip("MilestoneDecor slots only; matches MilestoneSO._id.")]
        [SerializeField] private string _milestoneId;

        [Tooltip("Static = true; Gear/MilestoneDecor = false (driven by services).")]
        [SerializeField] private bool _visibleFromStart;

        [Tooltip("Per-tier anchor/sort overrides (phone_slot only today).")]
        [SerializeField] private List<TierPlacement> _tierPlacements = new List<TierPlacement>();

        [Tooltip("Non-empty => repeat the sprite at these centre-x values " +
                 "(garland only: 80,240,400,560,645).")]
        [SerializeField] private int[] _tileXNativePx = System.Array.Empty<int>();

        public string Id => _id;
        public RoomSlotKind Kind => _kind;
        public Vector2Int AnchorNativePx => _anchorNativePx;
        public int SortOrder => _sortOrder;
        public Sprite StaticSprite => _staticSprite;
        public string GearLineId => _gearLineId;
        public string MilestoneId => _milestoneId;
        public bool VisibleFromStart => _visibleFromStart;
        public IReadOnlyList<TierPlacement> TierPlacements => _tierPlacements;
        public IReadOnlyList<int> TileXNativePx => _tileXNativePx;

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogError($"PropSlotSO '{name}': _id must not be empty.", this);
            }

            switch (_kind)
            {
                case RoomSlotKind.Static when _staticSprite == null:
                    Debug.LogError($"PropSlotSO '{name}': Static slot requires _staticSprite.", this);
                    break;
                case RoomSlotKind.Gear when string.IsNullOrEmpty(_gearLineId):
                    Debug.LogError($"PropSlotSO '{name}': Gear slot requires _gearLineId.", this);
                    break;
                case RoomSlotKind.MilestoneDecor when string.IsNullOrEmpty(_milestoneId):
                    Debug.LogError($"PropSlotSO '{name}': MilestoneDecor slot requires _milestoneId.", this);
                    break;
            }

            if (_anchorNativePx.x < 0 || _anchorNativePx.x > 645 || _anchorNativePx.y < 0 || _anchorNativePx.y > 560)
            {
                Debug.LogError($"PropSlotSO '{name}': anchor {_anchorNativePx} outside [0,645]x[0,560].", this);
            }

            for (int i = 0; i < _tierPlacements.Count; i++)
            {
                if (_tierPlacements[i].Tier < 1)
                {
                    Debug.LogError($"PropSlotSO '{name}': tier override {i} has tier < 1.", this);
                }
                for (int j = i + 1; j < _tierPlacements.Count; j++)
                {
                    if (_tierPlacements[i].Tier == _tierPlacements[j].Tier)
                    {
                        Debug.LogError($"PropSlotSO '{name}': duplicate tier override for tier {_tierPlacements[i].Tier}.", this);
                    }
                }
            }
        }
    }
}
