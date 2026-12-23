using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>SPEC-milestones.md §3.1. Mirrors GearSO/EventSO house style:
    /// [SerializeField] private + public getters, OnValidate with Debug.LogError(this).
    /// No Sprite/Vector2Int crosses into Core (noEngineReferences) — Presentation
    /// resolves visuals by id via ResolveMilestoneVisuals.</summary>
    [CreateAssetMenu(menuName = "Influence/Milestone", fileName = "Milestone")]
    public sealed class MilestoneSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField, Min(1)] private int _followerThreshold;
        [SerializeField] private string _title;
        [SerializeField] private string _cardHeadline;
        [SerializeField, TextArea] private string _flavorText;
        [SerializeField, Min(0)] private long _cashBonus;

        [Tooltip("Save-safe/logging key even when the sprite is null — mirrors GearSO._roomPropSpriteId.")]
        [SerializeField] private string _decorSpriteId;
        [SerializeField] private Sprite _decorSprite;

        [Tooltip("DEAD (room v2): superseded by PropSlotSO's centre-bottom 645x560 anchor " +
                 "(SPEC-room-v2.md F6 — kept unread, no field removal).")]
        [SerializeField] private Vector2Int _decorAnchorRoomPx;

        [Tooltip("DEAD (room v2): superseded by PropSlotSO._sortOrder (SPEC-room-v2.md F6 " +
                 "— kept unread, no field removal).")]
        [SerializeField] private int _decorPaintOrder = 5;

        [Tooltip("Optional; card falls back to the decor sprite.")]
        [SerializeField] private Sprite _cardIcon;

        public string Id => _id;
        public int FollowerThreshold => _followerThreshold;
        public string Title => _title;
        public string CardHeadline => _cardHeadline;
        public string FlavorText => _flavorText;
        public long CashBonus => _cashBonus;
        public string DecorSpriteId => _decorSpriteId;
        public Sprite DecorSprite => _decorSprite;
        public Vector2Int DecorAnchorRoomPx => _decorAnchorRoomPx;
        public int DecorPaintOrder => _decorPaintOrder;
        public Sprite CardIcon => _cardIcon;

        /// <summary>Empty _cardHeadline ⇒ derived FormatExact(threshold) + " FOLLOWERS".
        /// Presentation-only formatting (no digit-grouping in Core) — Core keeps the
        /// exact string the asset carries (or the digit-free numeral fallback below).</summary>
        public string ResolvedCardHeadline =>
            string.IsNullOrEmpty(_cardHeadline)
                ? _followerThreshold.ToString("N0", CultureInfo.InvariantCulture) + " FOLLOWERS"
                : _cardHeadline;

        public MilestoneDef ToCore()
        {
            return new MilestoneDef(_id, _followerThreshold, _title, ResolvedCardHeadline, _flavorText, _cashBonus);
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogError($"MilestoneSO '{name}': _id must not be empty.", this);
            }
            if (_followerThreshold <= 0)
            {
                Debug.LogError($"MilestoneSO '{name}': _followerThreshold must be > 0 (currently {_followerThreshold}).", this);
            }
            if (string.IsNullOrEmpty(_title))
            {
                Debug.LogError($"MilestoneSO '{name}': _title must not be empty.", this);
            }
            else if (_title.Length > 14)
            {
                Debug.LogError($"MilestoneSO '{name}': _title '{_title}' exceeds 14 chars.", this);
            }
            if (_cashBonus < 0)
            {
                Debug.LogError($"MilestoneSO '{name}': _cashBonus must be >= 0 (currently {_cashBonus}).", this);
            }
            if (string.IsNullOrEmpty(_decorSpriteId))
            {
                Debug.LogError($"MilestoneSO '{name}': _decorSpriteId must not be empty.", this);
            }
            if (!string.IsNullOrEmpty(_flavorText) && _flavorText.Length > 60)
            {
                Debug.LogError($"MilestoneSO '{name}': _flavorText exceeds 60 chars.", this);
            }
        }
    }
}
