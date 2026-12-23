using Game.Core.Economy;
using UnityEngine;

namespace Game.Data
{
    /// <summary>SPEC-economy-income.md §2.1: mirrors GearSO's shape. PayLadder empty ==
    /// flat Pay; non-empty means a finite, declining-rung hustle (sell-stuff).</summary>
    [CreateAssetMenu(menuName = "Influence/Hustle", fileName = "Hustle")]
    public sealed class HustleSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField, Min(1)] private int _ticks = 1;
        [SerializeField, Min(0)] private long _pay;
        [SerializeField, Min(0)] private int _maxUses;

        [Tooltip("Empty == flat Pay. Non-empty == Pay for use #0, #1, ... (finite hustles).")]
        [SerializeField] private long[] _payLadder = System.Array.Empty<long>();

        [SerializeField, Min(0)] private int _minFollowers;
        [SerializeField, Min(0)] private int _maxFollowers;

        [Tooltip("Phase-3 flavor-copy SLOT COUNT -- must equal _flavorLines.Length.")]
        [SerializeField, Min(1)] private int _flavorLineCount = 1;

        [Tooltip("PLAN-economy-pacing-v2 Phase 4: CONTENT-PACK-economy-v1.md §1's rotating " +
                 "lines, in FlavorIndex order (increments once per successful use, no RNG).")]
        [SerializeField, TextArea] private string[] _flavorLines = System.Array.Empty<string>();

        [SerializeField] private Sprite _icon;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public int Ticks => _ticks;
        public long Pay => _pay;
        public int MaxUses => _maxUses;
        public long[] PayLadder => _payLadder;
        public int MinFollowers => _minFollowers;
        public int MaxFollowers => _maxFollowers;
        public int FlavorLineCount => _flavorLineCount;
        public Sprite Icon => _icon;

        /// <summary>Presentation-only (never read by Core -- HustleRecord.FlavorIndex is
        /// the only save state). index is expected in [0, FlavorLineCount); modulo-safe
        /// against a shorter authored array so a missing line degrades to "" rather than
        /// throwing.</summary>
        public string FlavorLine(int index)
        {
            if (_flavorLines == null || _flavorLines.Length == 0) return "";
            return _flavorLines[((index % _flavorLines.Length) + _flavorLines.Length) % _flavorLines.Length];
        }

        public HustleDef ToCore()
        {
            return new HustleDef(_id, _displayName, _ticks, _pay, _maxUses,
                (long[])_payLadder.Clone(), _minFollowers, _maxFollowers, _flavorLineCount);
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogError($"HustleSO '{name}': _id must not be empty.", this);
            }
            if (_maxFollowers != 0 && _maxFollowers <= _minFollowers)
            {
                Debug.LogError($"HustleSO '{name}': _maxFollowers must be 0 or > _minFollowers.", this);
            }
            if (_payLadder != null && _payLadder.Length > 0 && _maxUses != _payLadder.Length)
            {
                Debug.LogError($"HustleSO '{name}': a ladder hustle's _maxUses ({_maxUses}) must equal its ladder length ({_payLadder.Length}).", this);
            }
            if (_flavorLines != null && _flavorLines.Length > 0 && _flavorLines.Length != _flavorLineCount)
            {
                Debug.LogError($"HustleSO '{name}': _flavorLines.Length ({_flavorLines.Length}) must equal _flavorLineCount ({_flavorLineCount}).", this);
            }
        }
    }
}
