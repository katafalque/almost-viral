using Game.Core.Creation;
using Game.Core.Scoring;
using UnityEngine;

namespace Game.Data
{
    /// <summary>SPEC-content-creation.md §4.4: shaped exactly like EventSO. The Freshness
    /// delta is never authorable (Concept decides Freshness, cards can never touch it).</summary>
    [CreateAssetMenu(menuName = "Influence/Opportunity Card", fileName = "OpportunityCard")]
    public sealed class OpportunityCardSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _title;
        [SerializeField, TextArea] private string _bodyText;
        [SerializeField, Min(0.0001f)] private float _weight = 1f;
        [SerializeField] private OpportunityTrigger _triggers = OpportunityTrigger.Always;
        [SerializeField] private string _requiredFormatId = "";
        [SerializeField, Min(0)] private int _minFollowers = 0;
        [SerializeField, Min(0)] private int _maxFollowers = 0; // 0 == unbounded

        [SerializeField] private int _deltaCreativity;
        [SerializeField] private int _deltaVisuals;
        [SerializeField] private int _deltaProduction;
        [SerializeField] private int _deltaEngagement;

        [SerializeField, Range(-50, 100)] private int _reachPercent = 0;
        [SerializeField] private bool _isSkip = false;

        public string Id => _id;
        public string Title => _title;
        public string BodyText => _bodyText;
        public float Weight => _weight;
        public OpportunityTrigger Triggers => _triggers;
        public string RequiredFormatId => _requiredFormatId;
        public int MinFollowers => _minFollowers;
        public int MaxFollowers => _maxFollowers;
        public int ReachPercent => _reachPercent;
        public bool IsSkip => _isSkip;

        public OpportunityCardDef ToCore()
        {
            var delta = new int[5];
            delta[(int)ScoreCategory.Creativity] = _deltaCreativity;
            delta[(int)ScoreCategory.Visuals] = _deltaVisuals;
            delta[(int)ScoreCategory.Production] = _deltaProduction;
            delta[(int)ScoreCategory.Engagement] = _deltaEngagement;

            return new OpportunityCardDef(
                _id, _title, _bodyText, _weight, _triggers, _requiredFormatId ?? "",
                _minFollowers, _maxFollowers, delta, _reachPercent, _isSkip);
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogError($"OpportunityCardSO '{name}': _id must not be empty.", this);
            }
            if (_weight <= 0f)
            {
                Debug.LogError($"OpportunityCardSO '{name}': _weight must be > 0.", this);
            }
            if (_maxFollowers != 0 && _maxFollowers <= _minFollowers)
            {
                Debug.LogError($"OpportunityCardSO '{name}': _maxFollowers must be 0 or > _minFollowers.", this);
            }
        }
    }
}
