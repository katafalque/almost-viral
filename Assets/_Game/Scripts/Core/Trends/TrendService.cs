using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Owns the current trend as a pure function of (gameSeed, clock.CurrentDay). Persists
    /// nothing (SPEC-trends.md §1.5) — takes an int gameSeed, not a GameState, as a
    /// deliberate signal. The trend sequence depends on the topic id list ORDER passed to
    /// the ctor, not just membership: reordering the catalog is a design change for
    /// existing saves' future trends (nothing historical is affected — every post locks
    /// its own trend result at publish, §1.6).
    /// </summary>
    public sealed class TrendService
    {
        private readonly int _gameSeed;
        private readonly GameClock _clock;
        private readonly IReadOnlyList<string> _topicIds;
        private readonly TrendConfig _cfg;

        private int _cycleIndex;
        private string _currentTopicId;

        public string CurrentTopicId
        {
            get { EnsureCycle(); return _currentTopicId; }
        }

        public int CycleIndex
        {
            get { EnsureCycle(); return _cycleIndex; }
        }

        /// <summary>Computed from the clock every call, never stored. UI hook for Stage 4+.</summary>
        public int DaysRemainingInCycle
        {
            get
            {
                EnsureCycle();
                int period = _cfg.RotationPeriodDays;
                return period - (_clock.CurrentDay % period);
            }
        }

        public event Action<string, string> TrendChanged; // newTopicId, previousTopicId

        public TrendService(int gameSeed, GameClock clock, IReadOnlyList<string> topicIds, TrendConfig cfg)
        {
            _gameSeed = gameSeed;
            _clock = clock;
            _topicIds = topicIds;
            _cfg = cfg;

            _cycleIndex = _clock.CurrentDay / _cfg.RotationPeriodDays;
            _currentTopicId = TrendSelector.TrendForCycle(_gameSeed, _cycleIndex, _topicIds, _cfg);

            _clock.DayAdvanced += OnDayAdvanced;
        }

        public bool IsTrending(string topicId)
        {
            return topicId != null && topicId == CurrentTopicId;
        }

        public double MultiplierFor(string topicId)
        {
            return IsTrending(topicId) ? _cfg.OnTrendReachMultiplier : 1.0;
        }

        private void OnDayAdvanced(int day)
        {
            EnsureCycle();
        }

        /// <summary>
        /// Compares clock.CurrentDay/period against the cached cycle index and self-heals:
        /// one cycle forward steps a single O(1) PickForCycle call (exclude = current,
        /// matching the DayAdvanced-driven rotation path); any other delta (a multi-cycle
        /// jump, or the clock moving backwards) does a full O(cycles) re-walk via
        /// TrendForCycle. Correct even if a future stage seeks the clock without firing
        /// DayAdvanced per cycle crossed — Stage 4 offline catch-up needs no Resync API.
        /// </summary>
        private void EnsureCycle()
        {
            int period = _cfg.RotationPeriodDays;
            int targetIndex = _clock.CurrentDay / period;
            if (targetIndex == _cycleIndex) return;

            string previous = _currentTopicId;

            _currentTopicId = targetIndex == _cycleIndex + 1
                ? TrendSelector.PickForCycle(_gameSeed, targetIndex, _topicIds, _cfg, previous)
                : TrendSelector.TrendForCycle(_gameSeed, targetIndex, _topicIds, _cfg);

            _cycleIndex = targetIndex;

            if (_currentTopicId != previous)
            {
                TrendChanged?.Invoke(_currentTopicId, previous);
            }
        }
    }
}
