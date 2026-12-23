using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// The room-v2 panorama layout (SPEC-room-v2.md §4.4): shell sprite, ordered prop
    /// slots (list order == paint order, ascending _sortOrder — the same
    /// "insertion order == paint order" contract BuildGearSlots relied on), ambient
    /// waypoints and the two seated/lying character anchors. Mirrors the
    /// GearCatalogSO/MilestoneCatalogSO catalog pattern.
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Room/Room Layout", fileName = "RoomLayout")]
    public sealed class RoomLayoutSO : ScriptableObject
    {
        [SerializeField] private int _canvasNativeWidth = 645;
        [SerializeField] private int _canvasNativeHeight = 560;

        [SerializeField] private Sprite _shellSprite;

        [Tooltip("Paint order = list order; _sortOrder must be strictly ascending.")]
        [SerializeField] private List<PropSlotSO> _slots = new List<PropSlotSO>();

        [Tooltip("Ambient waypoints, native x. Index 0 MUST be the bed " +
                 "(AmbientStateMachine.BeginSleepSequence hardcodes index 0).")]
        [SerializeField] private float[] _waypointsNativeX = { 118f, 210f, 285f, 470f };

        [Tooltip("Standing feet row, native y (F11).")]
        [SerializeField] private float _characterFloorNativeY = 470f;

        [Tooltip("Sitting frame centre-bottom anchor (anchors.json char_desk).")]
        [SerializeField] private Vector2 _charDeskAnchorNativePx = new Vector2(470f, 450f);

        [Tooltip("Sleeping frame centre-bottom anchor — measured per SPEC-room-v2.md §7 " +
                 "(sighting shot (110,412); the measured value is authored here).")]
        [SerializeField] private Vector2 _charBedAnchorNativePx = new Vector2(110f, 412f);

        public int CanvasNativeWidth => _canvasNativeWidth;
        public int CanvasNativeHeight => _canvasNativeHeight;
        public Sprite ShellSprite => _shellSprite;
        public IReadOnlyList<PropSlotSO> Slots => _slots;
        public IReadOnlyList<float> WaypointsNativeX => _waypointsNativeX;
        public float CharacterFloorNativeY => _characterFloorNativeY;
        public Vector2 CharDeskAnchorNativePx => _charDeskAnchorNativePx;
        public Vector2 CharBedAnchorNativePx => _charBedAnchorNativePx;

        private void OnValidate()
        {
            // Slot ids unique; sort order strictly ascending in list order.
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i] == null) continue;
                for (int j = i + 1; j < _slots.Count; j++)
                {
                    if (_slots[j] != null && _slots[i].Id == _slots[j].Id)
                    {
                        Debug.LogError($"RoomLayoutSO '{name}': duplicate slot id '{_slots[i].Id}'.", this);
                    }
                }
                if (i > 0 && _slots[i - 1] != null && _slots[i].SortOrder <= _slots[i - 1].SortOrder)
                {
                    Debug.LogError($"RoomLayoutSO '{name}': _sortOrder not strictly ascending at index {i} " +
                                   $"('{_slots[i].Id}' {_slots[i].SortOrder} <= '{_slots[i - 1].Id}' {_slots[i - 1].SortOrder}).", this);
                }
            }

            // Waypoint 0 == bed_slot anchor x (AmbientStateMachine.BeginSleepSequence
            // hardcodes index 0 = bed).
            if (_waypointsNativeX != null && _waypointsNativeX.Length > 0)
            {
                foreach (PropSlotSO slot in _slots)
                {
                    if (slot != null && slot.Id == "bed_slot" &&
                        !Mathf.Approximately(_waypointsNativeX[0], slot.AnchorNativePx.x))
                    {
                        Debug.LogError($"RoomLayoutSO '{name}': waypoint 0 ({_waypointsNativeX[0]}) must equal " +
                                       $"bed_slot anchor x ({slot.AnchorNativePx.x}).", this);
                    }
                }

                for (int i = 0; i < _waypointsNativeX.Length; i++)
                {
                    if (_waypointsNativeX[i] < 37f || _waypointsNativeX[i] > 608f)
                    {
                        Debug.LogError($"RoomLayoutSO '{name}': waypoint {i} ({_waypointsNativeX[i]}) outside [37, 608].", this);
                    }
                    if (i > 0 && _waypointsNativeX[i] <= _waypointsNativeX[i - 1])
                    {
                        Debug.LogError($"RoomLayoutSO '{name}': waypoints not strictly ascending at index {i}.", this);
                    }
                }
            }
        }
    }
}
