using Game.Core;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Influence/Balance Config", fileName = "BalanceConfig")]
    public sealed class BalanceConfigSO : ScriptableObject
    {
        [Header("Curve")]
        [SerializeField] private int _postLifetimeDays = 14;
        [SerializeField] private float _followerReachRate = 0.40f;
        [SerializeField] private float _discoveryFlat = 40.0f;
        [SerializeField] private float _discoveryCoefficient = 22.0f;
        [SerializeField] private float _qualityFloor = 0.20f;
        [SerializeField] private float _qualityGain = 0.002f;
        [SerializeField] private float _rngMin = 0.85f;
        [SerializeField] private float _rngSpan = 0.30f;
        [SerializeField]
        private int[] _curveWeightsPerMille =
        {
            210, 270, 165, 110, 75, 52, 36, 26, 18, 13, 9, 7, 5, 4
        };

        [Header("Freshness")]
        [SerializeField] private int[] _freshnessPenaltiesByLag = { 4, 3, 2, 1 };
        [SerializeField] private int _topicHistoryLength = 8;

        [Header("Followers")]
        [SerializeField] private float _conversionBaseRate = 0.10f;
        [SerializeField] private float _conversionSoftCap = 5000.0f;
        [SerializeField] private float _conversionQualityFloor = 0.60f;
        [SerializeField] private float _conversionQualityGain = 0.40f;

        [Header("Clock")]
        [SerializeField] private float _realSecondsPerGameDay = 5.0f;
        [SerializeField] private int _ticksPerGameDay = 8;

        [Header("Gear")]
        [Tooltip("Floor gear-adjusted score variance can never drop below. See SPEC-money-gear.md §2.1/§4.4.")]
        [SerializeField] private float _minScoreVariance = 0.5f;

        public int PostLifetimeDays => _postLifetimeDays;
        public float FollowerReachRate => _followerReachRate;
        public float DiscoveryFlat => _discoveryFlat;
        public float DiscoveryCoefficient => _discoveryCoefficient;
        public float QualityFloor => _qualityFloor;
        public float QualityGain => _qualityGain;
        public float RngMin => _rngMin;
        public float RngSpan => _rngSpan;
        public int[] CurveWeightsPerMille => _curveWeightsPerMille;
        public int[] FreshnessPenaltiesByLag => _freshnessPenaltiesByLag;
        public int TopicHistoryLength => _topicHistoryLength;
        public float ConversionBaseRate => _conversionBaseRate;
        public float ConversionSoftCap => _conversionSoftCap;
        public float ConversionQualityFloor => _conversionQualityFloor;
        public float ConversionQualityGain => _conversionQualityGain;
        public float RealSecondsPerGameDay => _realSecondsPerGameDay;
        public int TicksPerGameDay => _ticksPerGameDay;
        public float MinScoreVariance => _minScoreVariance;

        public BalanceConfig ToCore()
        {
            return new BalanceConfig
            {
                PostLifetimeDays = _postLifetimeDays,
                FollowerReachRate = _followerReachRate,
                DiscoveryFlat = _discoveryFlat,
                DiscoveryCoefficient = _discoveryCoefficient,
                QualityFloor = _qualityFloor,
                QualityGain = _qualityGain,
                RngMin = _rngMin,
                RngSpan = _rngSpan,
                CurveWeightsPerMille = (int[])_curveWeightsPerMille.Clone(),
                FreshnessPenaltiesByLag = (int[])_freshnessPenaltiesByLag.Clone(),
                TopicHistoryLength = _topicHistoryLength,
                ConversionBaseRate = _conversionBaseRate,
                ConversionSoftCap = _conversionSoftCap,
                ConversionQualityFloor = _conversionQualityFloor,
                ConversionQualityGain = _conversionQualityGain,
                RealSecondsPerGameDay = _realSecondsPerGameDay,
                TicksPerGameDay = _ticksPerGameDay,
                MinScoreVariance = _minScoreVariance,
            };
        }

        private void OnValidate()
        {
            if (_curveWeightsPerMille == null || _curveWeightsPerMille.Length != _postLifetimeDays)
            {
                Debug.LogError(
                    $"BalanceConfigSO: CurveWeightsPerMille.Length ({_curveWeightsPerMille?.Length ?? 0}) " +
                    $"must equal PostLifetimeDays ({_postLifetimeDays}).", this);
                return;
            }

            int sum = 0;
            for (int i = 0; i < _curveWeightsPerMille.Length; i++) sum += _curveWeightsPerMille[i];

            if (sum != 1000)
            {
                Debug.LogError($"BalanceConfigSO: CurveWeightsPerMille must sum to 1000 (currently {sum}).", this);
            }
        }
    }
}
