using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Mirrors EconomyConfig. Separate from BalanceConfigSO deliberately — money
    /// tuning is a distinct designer concern from the like-curve math. See
    /// SPEC-money-gear.md §4.1.
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Economy Config", fileName = "EconomyConfig")]
    public sealed class EconomyConfigSO : ScriptableObject
    {
        [SerializeField] private long _startingCash = 60;
        [SerializeField] private int _rateMicrosBase = 60_000;
        [SerializeField] private int _rateMicrosBonus = 90_000;
        [SerializeField] private int _rateHalfFollowers = 4_000;
        [SerializeField] private float _minScoreVariance = 0.5f;

        public long StartingCash => _startingCash;
        public int RateMicrosBase => _rateMicrosBase;
        public int RateMicrosBonus => _rateMicrosBonus;
        public int RateHalfFollowers => _rateHalfFollowers;
        public float MinScoreVariance => _minScoreVariance;

        public EconomyConfig ToCore()
        {
            return new EconomyConfig
            {
                StartingCash = _startingCash,
                RateMicrosBase = _rateMicrosBase,
                RateMicrosBonus = _rateMicrosBonus,
                RateHalfFollowers = _rateHalfFollowers,
                MinScoreVariance = _minScoreVariance,
            };
        }
    }
}
