using Game.Core.Mastery;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Mirrors MasteryConfig. See SPEC-content-mastery.md §3/§4/§5. Field
    /// initializers deliberately match MasteryConfig.Default() (the frozen fixture,
    /// project policy F3) -- this generation of specs ships no retune.</summary>
    [CreateAssetMenu(menuName = "Influence/Mastery Config", fileName = "MasteryConfig")]
    public sealed class MasteryConfigSO : ScriptableObject
    {
        [SerializeField] private int _xpBase = 10;
        [SerializeField] private int _xpPerScorePoint = 1;
        [SerializeField] private int[] _tierThresholds = { 0, 120, 360, 800 };
        [SerializeField] private string[] _tierNames = { "Newbie", "Familiar", "Skilled", "Expert" };
        [SerializeField] private int _minSpecializationTier = 1;

        [SerializeField] private int _hypeMinScoreSum = 14;
        [SerializeField] private int _hypeBasePermille = 15;
        [SerializeField] private int _hypeScorePermillePerPoint = 9;
        [SerializeField] private int _hypeTrendPermille = 55;
        [SerializeField] private int[] _hypeMasteryPermilleByTier = { 0, 25, 60, 110 };
        [SerializeField] private int _hypeMaxPermille = 400;
        [SerializeField] private double _hypeReachMultiplier = 2.2;

        [SerializeField] private int _offSpecChurnPermille = 4;
        [SerializeField] private int _offSpecChurnMaxPerPost = 40;
        [SerializeField] private int[] _offSpecChurnTierSoftenPermille = { 1000, 750, 400, 0 };
        [SerializeField] private int _offSpecChurnMinTier = 3;

        [SerializeField] private int _pivotGraceDays = 7;
        [SerializeField] private int _pivotCooldownDays = 21;
        [SerializeField] private int _pivotGraceChurnPermille = 250;

        public MasteryConfig ToCore()
        {
            return new MasteryConfig
            {
                XpBase = _xpBase,
                XpPerScorePoint = _xpPerScorePoint,
                TierThresholds = (int[])_tierThresholds.Clone(),
                TierNames = (string[])_tierNames.Clone(),
                MinSpecializationTier = _minSpecializationTier,
                HypeMinScoreSum = _hypeMinScoreSum,
                HypeBasePermille = _hypeBasePermille,
                HypeScorePermillePerPoint = _hypeScorePermillePerPoint,
                HypeTrendPermille = _hypeTrendPermille,
                HypeMasteryPermilleByTier = (int[])_hypeMasteryPermilleByTier.Clone(),
                HypeMaxPermille = _hypeMaxPermille,
                HypeReachMultiplier = _hypeReachMultiplier,
                OffSpecChurnPermille = _offSpecChurnPermille,
                OffSpecChurnMaxPerPost = _offSpecChurnMaxPerPost,
                OffSpecChurnTierSoftenPermille = (int[])_offSpecChurnTierSoftenPermille.Clone(),
                OffSpecChurnMinTier = _offSpecChurnMinTier,
                PivotGraceDays = _pivotGraceDays,
                PivotCooldownDays = _pivotCooldownDays,
                PivotGraceChurnPermille = _pivotGraceChurnPermille,
            };
        }
    }
}
