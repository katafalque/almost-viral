using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Mirrors DayCycleConfig. See SPEC-content-pacing.md §6. Class field initializers
    /// deliberately match DayCycleConfig.Default() (the frozen fixture) — this asset's
    /// serialized values in the .asset file are the same defaults here (no retune needed
    /// for this config; the retune touches BalanceConfig only).
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Day Cycle Config", fileName = "DayCycleConfig")]
    public sealed class DayCycleConfigSO : ScriptableObject
    {
        [SerializeField] private int _wakeTickOfDay = 2;
        [SerializeField] private int _nightStartTickOfDay = 7;
        [SerializeField] private int[] _creationStageTicks = { 1, 1, 1 };
        [SerializeField] private int _burnoutWindowTicks = 8;
        [SerializeField] private int[] _burnoutScorePermille = { 1000, 650, 400 };
        // SPEC-content-scores.md §4.1: raised 3 -> 5 (not split fixture-vs-asset per
        // project policy F3 -- this one number is universal, not a balance knob).
        [SerializeField] private int _minEffectiveScoreSum = 5;

        public int WakeTickOfDay => _wakeTickOfDay;
        public int NightStartTickOfDay => _nightStartTickOfDay;
        public int[] CreationStageTicks => _creationStageTicks;
        public int BurnoutWindowTicks => _burnoutWindowTicks;
        public int[] BurnoutScorePermille => _burnoutScorePermille;
        public int MinEffectiveScoreSum => _minEffectiveScoreSum;

        public DayCycleConfig ToCore()
        {
            return new DayCycleConfig
            {
                WakeTickOfDay = _wakeTickOfDay,
                NightStartTickOfDay = _nightStartTickOfDay,
                CreationStageTicks = (int[])_creationStageTicks.Clone(),
                BurnoutWindowTicks = _burnoutWindowTicks,
                BurnoutScorePermille = (int[])_burnoutScorePermille.Clone(),
                MinEffectiveScoreSum = _minEffectiveScoreSum,
            };
        }
    }
}
