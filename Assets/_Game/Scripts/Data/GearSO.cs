using Game.Core;
using Game.Core.Scoring;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Single purchasable gear tier. See SPEC-money-gear.md §4.1 (legacy
    /// triangular-draw fields) and SPEC-content-gear.md §2/§5 (plan-path payload).</summary>
    [CreateAssetMenu(menuName = "Influence/Gear", fileName = "Gear")]
    public sealed class GearSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _lineId;
        [SerializeField, Min(1)] private int _tier = 1;
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private long _cost;
        [SerializeField] private ScoreAxis _axis;
        [SerializeField] private float _baselineBonus;

        [Tooltip("Must be <= 0 — gear only ever tightens variance.")]
        [SerializeField] private float _varianceDelta;

        // SPEC-content-gear.md §5: the plan-path payload. There is no Freshness field --
        // ToCore() writes a literal 0 into that index of both arrays (§5: "gear never
        // touches Freshness" becomes a shape a designer cannot express).
        [SerializeField, Range(0, 3)] private int _bonusPoints;
        [SerializeField, Range(0, 2)] private int _capBonusCreativity;
        [SerializeField, Range(0, 2)] private int _capBonusVisuals;
        [SerializeField, Range(0, 2)] private int _capBonusProduction;
        [SerializeField, Range(0, 2)] private int _capBonusEngagement;
        [SerializeField, Range(0f, 2f)] private float _baselineCreativity;
        [SerializeField, Range(0f, 2f)] private float _baselineVisuals;
        [SerializeField, Range(0f, 2f)] private float _baselineProduction;
        [SerializeField, Range(0f, 2f)] private float _baselineEngagement;
        [SerializeField, Range(0, 2)] private int _stageTickReduction;

        [SerializeField] private Sprite _shopIcon;

        [Tooltip("Sprite file name minus the spr_ prefix and extension (e.g. prop_ringlight_t1). Save-safe/logging key even when _roomPropSprite is null.")]
        [SerializeField] private string _roomPropSpriteId;

        [SerializeField] private Sprite _roomPropSprite;

        [Tooltip("DEAD (room v2): superseded by PropSlotSO's centre-bottom 645x560 anchor " +
                 "(SPEC-room-v2.md F6 — kept unread, no field removal). ToCore() never reads this.")]
        [SerializeField] private Vector2Int _roomPropAnchorRoomPx;

        public string Id => _id;
        public string LineId => _lineId;
        public int Tier => _tier;
        public string DisplayName => _displayName;
        public string Description => _description;
        public long Cost => _cost;
        public ScoreAxis Axis => _axis;
        public float BaselineBonus => _baselineBonus;
        public float VarianceDelta => _varianceDelta;

        public int BonusPoints => _bonusPoints;
        public int CapBonusCreativity => _capBonusCreativity;
        public int CapBonusVisuals => _capBonusVisuals;
        public int CapBonusProduction => _capBonusProduction;
        public int CapBonusEngagement => _capBonusEngagement;
        public float BaselineCreativity => _baselineCreativity;
        public float BaselineVisuals => _baselineVisuals;
        public float BaselineProduction => _baselineProduction;
        public float BaselineEngagement => _baselineEngagement;
        public int StageTickReduction => _stageTickReduction;

        public Sprite ShopIcon => _shopIcon;
        public string RoomPropSpriteId => _roomPropSpriteId;
        public Sprite RoomPropSprite => _roomPropSprite;
        public Vector2Int RoomPropAnchorRoomPx => _roomPropAnchorRoomPx;

        public GearDef ToCore()
        {
            // Index [Freshness] stays a literal 0 in both arrays -- gear can never touch
            // Freshness (SPEC-content-gear.md §5); there is no serialized field for it.
            var capBonus = new int[5];
            capBonus[(int)ScoreCategory.Creativity] = _capBonusCreativity;
            capBonus[(int)ScoreCategory.Visuals] = _capBonusVisuals;
            capBonus[(int)ScoreCategory.Production] = _capBonusProduction;
            capBonus[(int)ScoreCategory.Engagement] = _capBonusEngagement;

            var baselineBonus = new double[5];
            baselineBonus[(int)ScoreCategory.Creativity] = _baselineCreativity;
            baselineBonus[(int)ScoreCategory.Visuals] = _baselineVisuals;
            baselineBonus[(int)ScoreCategory.Production] = _baselineProduction;
            baselineBonus[(int)ScoreCategory.Engagement] = _baselineEngagement;

            return new GearDef(_id, _lineId, _tier, _cost, _axis, _baselineBonus, _varianceDelta,
                _bonusPoints, capBonus, baselineBonus, _stageTickReduction);
        }

        private void OnValidate()
        {
            if (_varianceDelta > 0f)
            {
                Debug.LogError($"GearSO '{name}': _varianceDelta must be <= 0 (currently {_varianceDelta}).", this);
            }
            if (_cost <= 0)
            {
                Debug.LogError($"GearSO '{name}': _cost must be > 0 (currently {_cost}).", this);
            }
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogError($"GearSO '{name}': _id must not be empty.", this);
            }
            if (string.IsNullOrEmpty(_roomPropSpriteId))
            {
                Debug.LogError($"GearSO '{name}': _roomPropSpriteId must not be empty.", this);
            }

            // SPEC-content-gear.md §5: GearCatalogSO.OnValidate additions.
            if (_bonusPoints < 0 || _bonusPoints > 3)
            {
                Debug.LogError($"GearSO '{name}': _bonusPoints must be in [0,3] (currently {_bonusPoints}).", this);
            }
            CheckCapRange(_capBonusCreativity, nameof(_capBonusCreativity));
            CheckCapRange(_capBonusVisuals, nameof(_capBonusVisuals));
            CheckCapRange(_capBonusProduction, nameof(_capBonusProduction));
            CheckCapRange(_capBonusEngagement, nameof(_capBonusEngagement));
            CheckBaselineRange(_baselineCreativity, nameof(_baselineCreativity));
            CheckBaselineRange(_baselineVisuals, nameof(_baselineVisuals));
            CheckBaselineRange(_baselineProduction, nameof(_baselineProduction));
            CheckBaselineRange(_baselineEngagement, nameof(_baselineEngagement));
            if (_stageTickReduction < 0 || _stageTickReduction > 2)
            {
                Debug.LogError($"GearSO '{name}': _stageTickReduction must be in [0,2] (currently {_stageTickReduction}).", this);
            }
        }

        private void CheckCapRange(int value, string fieldName)
        {
            if (value < 0 || value > 2)
            {
                Debug.LogError($"GearSO '{name}': {fieldName} must be in [0,2] (currently {value}).", this);
            }
        }

        private void CheckBaselineRange(float value, string fieldName)
        {
            if (value < 0f || value > 2f)
            {
                Debug.LogError($"GearSO '{name}': {fieldName} must be in [0,2] (currently {value}).", this);
            }
        }
    }
}
