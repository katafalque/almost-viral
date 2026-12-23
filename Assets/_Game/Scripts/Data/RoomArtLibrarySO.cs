using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Single source of truth for every diorama sprite/animation (SPEC-pixel-pivot-phase4 §4.3).
    /// Replaces the seven loose sprite fields on UIRootController with one asset reference.
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Room Art Library", fileName = "RoomArtLibrary")]
    public sealed class RoomArtLibrarySO : ScriptableObject
    {
        [Header("Room (DEAD — room v2: superseded by RoomLayoutSO/PropSlotSO, F6)")]
        [Tooltip("DEAD (room v2): superseded by RoomLayoutSO._shellSprite (SPEC-room-v2.md F6).")]
        [SerializeField] private Sprite _roomBg;

        [Tooltip("DEAD (room v2): the 645x560 shell needs no floor extension (SPEC-room-v2.md F6).")]
        [SerializeField] private Sprite _roomFloorExt;

        [Header("Props (DEAD — room v2: superseded by PropSlotSO assets, F6)")]
        [Tooltip("DEAD (room v2): superseded by PropSlot_bed_slot (SPEC-room-v2.md F6).")]
        [SerializeField] private Sprite _propBed;
        [Tooltip("DEAD (room v2): retired — bed_front_slot replaces the sandwich (SPEC-room-v2.md F6).")]
        [SerializeField] private Sprite _propBlanketEdge;
        [Tooltip("DEAD (room v2): superseded by PropSlot_desk_slot (SPEC-room-v2.md F6).")]
        [SerializeField] private Sprite _propDesk;
        [Tooltip("DEAD (room v2): superseded by PropSlot_chair_slot (SPEC-room-v2.md F6).")]
        [SerializeField] private Sprite _propChair;
        [Tooltip("DEAD (room v2): ringlight slot is empty until t1 (SPEC-room-v2.md F3/F6).")]
        [SerializeField] private Sprite _propRingLight;
        [Tooltip("DEAD (room v2): superseded by PropSlot_shelf_slot (SPEC-room-v2.md F6).")]
        [SerializeField] private Sprite _propShelfDecor;
        [Tooltip("DEAD (room v2): superseded by PropSlot_plant_slot (SPEC-room-v2.md F6).")]
        [SerializeField] private Sprite _propPlant;

        [Header("Character")]
        [SerializeField] private Sprite _charSitting;
        [SerializeField] private CharacterAnimSO _idle;
        [SerializeField] private CharacterAnimSO _walk;
        [SerializeField] private CharacterAnimSO _selfie;
        [SerializeField] private CharacterAnimSO _thinking;
        [SerializeField] private CharacterAnimSO _sleeping;

        [Tooltip("SPEC-milestones.md §3.4/§7.3: may be left null — RoomDioramaView falls back to Idle.")]
        [SerializeField] private CharacterAnimSO _celebrate;

        [Header("FX (3 frames each, small -> large)")]
        [SerializeField] private Sprite[] _sparkleFrames;
        [SerializeField] private Sprite[] _thoughtDots;
        [SerializeField] private Sprite[] _zzzFrames;

        public Sprite RoomBg => _roomBg;
        public Sprite RoomFloorExt => _roomFloorExt;

        public Sprite PropBed => _propBed;
        public Sprite PropBlanketEdge => _propBlanketEdge;
        public Sprite PropDesk => _propDesk;
        public Sprite PropChair => _propChair;
        public Sprite PropRingLight => _propRingLight;
        public Sprite PropShelfDecor => _propShelfDecor;
        public Sprite PropPlant => _propPlant;

        public Sprite CharSitting => _charSitting;
        public CharacterAnimSO Idle => _idle;
        public CharacterAnimSO Walk => _walk;
        public CharacterAnimSO Selfie => _selfie;
        public CharacterAnimSO Thinking => _thinking;
        public CharacterAnimSO Sleeping => _sleeping;
        public CharacterAnimSO Celebrate => _celebrate;

        public IReadOnlyList<Sprite> SparkleFrames => _sparkleFrames;
        public IReadOnlyList<Sprite> ThoughtDots => _thoughtDots;
        public IReadOnlyList<Sprite> ZzzFrames => _zzzFrames;
    }
}
