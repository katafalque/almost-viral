using System;

namespace Game.Core
{
    /// <summary>SPEC-economy-time.md §5. Wallet.CashChanged is the single accumulation
    /// point for DayCashIn/DayCashOut -- hustle pay, post payouts, gear purchases,
    /// budget spend and bills all already flow through Wallet, so nothing here needs to
    /// know about any of those systems individually. Subscribes clock.DayAdvanced LAST
    /// in the construction chain (§5.3) so a same-tick bill charge always lands inside
    /// the summary it produces.</summary>
    public sealed class DayRolloverService
    {
        private readonly GameState _state;
        private readonly GameClock _clock;
        private readonly BalanceConfig _bal;
        private readonly Func<bool> _isCreationActive;

        private bool _hasDeferred;
        private DaySummary _deferred;

        public bool Suppressed { get; set; }

        public event Action<DaySummary> DayRolled;

        public DayRolloverService(GameState state, GameClock clock, Wallet wallet, BalanceConfig bal, Func<bool> isCreationActive)
        {
            _state = state;
            _clock = clock;
            _bal = bal;
            _isCreationActive = isCreationActive ?? (() => false);

            // EnergyService-sentinel device: a fresh game, a migrated save and a
            // hand-truncated file are all covered identically by this one line.
            if (_state.DayStartFollowers == GameState.DayStartFollowersUnset)
            {
                _state.DayStartFollowers = _state.Followers;
            }

            wallet.CashChanged += OnCashChanged;
            _clock.DayAdvanced += OnDayAdvanced;
        }

        /// <summary>Today so far -- feeds the Phase-4 wallet-delta chip. Does not reset
        /// anything.</summary>
        public DaySummary Live => BuildSummary(GameTime.DisplayDay(_clock.TotalTicks, _clock.TicksPerGameDay));

        /// <summary>Called by SimulationFacade at publish AND at cancel -- unlike
        /// BillService, both session-end paths re-check immediately (test 10).</summary>
        public void SessionEnded()
        {
            if (!_hasDeferred) return;
            _hasDeferred = false;
            DayRolled?.Invoke(_deferred);
        }

        private void OnCashChanged(long newTotal, long delta)
        {
            if (delta > 0) _state.DayCashIn += delta;
            else if (delta < 0) _state.DayCashOut += -delta;
        }

        private void OnDayAdvanced(int day)
        {
            DaySummary summary = BuildSummary(day);

            // Reset ALWAYS happens, even while Suppressed -- so the first live day after
            // a suppressed catch-up span is accurate (§5.5 edge case 1).
            _state.DayCashIn = 0;
            _state.DayCashOut = 0;
            _state.DayStartFollowers = _state.Followers;
            _state.HustleTicksUsedToday = 0; // R4 (SPEC-economy-time.md §5.4): the ONLY reset.

            if (Suppressed) return;

            if (_isCreationActive())
            {
                _hasDeferred = true;
                _deferred = summary; // one-slot overwrite, never queued
                return;
            }

            DayRolled?.Invoke(summary);
        }

        private DaySummary BuildSummary(int displayDay)
        {
            int postsRunning = 0;
            int postsFinishingTomorrow = 0;
            foreach (ContentPiece p in _state.Posts)
            {
                if (!p.IsComplete) postsRunning++;
                if (p.DaysCompleted == _bal.PostLifetimeDays - 1) postsFinishingTomorrow++;
            }

            int followerDelta = _state.DayStartFollowers >= 0 ? _state.Followers - _state.DayStartFollowers : 0;

            return new DaySummary(displayDay, _state.DayCashIn, _state.DayCashOut, followerDelta, postsRunning, postsFinishingTomorrow);
        }
    }
}
