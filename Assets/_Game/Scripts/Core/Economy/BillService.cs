using System;

namespace Game.Core.Economy
{
    /// <summary>SPEC-economy-income.md §3.2/§3.4/§6. Evaluated on clock.DayAdvanced --
    /// the MilestoneService precedent. Deferred (never dropped) while a creation session
    /// is active (Spec A §3 guard 2 -- rent never fires mid-shoot); a publish re-checks
    /// immediately via SessionEnded(), a cancel self-heals on the next natural
    /// DayAdvanced because LastBillDay was never advanced (§3.2 -- no save key, no
    /// reconciliation code).</summary>
    public sealed class BillService
    {
        private readonly GameState _state;
        private readonly GameClock _clock;
        private readonly Wallet _wallet;
        private readonly BillConfig _cfg;
        private readonly Func<bool> _isCreationActive;

        private bool _deferred;
        private int _deferredDay;

        /// <summary>SPEC-economy-income.md §8 (revision 1, the two-day amber warning):
        /// latches true the first time BillDueSoon fires for the CURRENT bill cycle so
        /// it fires at most once per cycle. Reset when a bill actually charges
        /// (ChargeBill -- a new cycle begins) and when TryPayNow clears the debt early
        /// (the concern that triggered the warning is resolved). In-memory only, no
        /// save key -- a missed warning after an app kill is a lost toast, never a lost
        /// dollar (Spec D §5 F-D2 reasoning, cited by §8 itself).</summary>
        private bool _warnedThisCycle;

        public event Action<long, long> BillPaid;                // amountPaid, tierAmount
        public event Action<long, long> BillMissed;               // amountDue, arrearsAfter
        public event Action<int> ConsequenceWeekChanged;          // untilDay, -1 == ended

        /// <summary>SPEC-economy-income.md §8 (revision 1): fires at most once per bill
        /// cycle, on DayAdvanced, when DaysUntilDue &lt;= BillConfig.WarningDays AND
        /// Wallet.Cash &lt; AmountDue. Presentation-only in effect (no cost, no gate, no
        /// balance change) -- converts an ambush into a choice.</summary>
        public event Action<long, int> BillDueSoon;                // amountDue, daysUntil

        public BillService(GameState state, GameClock clock, Wallet wallet, BillConfig cfg, Func<bool> isCreationActive)
        {
            _state = state;
            _clock = clock;
            _wallet = wallet;
            _cfg = cfg;
            _isCreationActive = isCreationActive ?? (() => false);
            _clock.DayAdvanced += OnDayAdvanced;
        }

        public long CurrentTierAmount => _cfg.TierAmountFor(_state.Followers);

        public long AmountDue => CurrentTierAmount + _state.BillArrears;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 6: exposes the §8 warning
        /// threshold so Presentation's "chip renders amber" state can share the exact
        /// same number BillDueSoon fires on, instead of duplicating a magic "2".</summary>
        public int WarningDays => _cfg.WarningDays;

        public int DaysUntilDue
        {
            get
            {
                int nextDue = Math.Max(_cfg.FirstBillDay, _state.LastBillDay + _cfg.DaysPerBillCycle);
                int remaining = nextDue - _clock.CurrentDay;
                return remaining < 0 ? 0 : remaining;
            }
        }

        public bool IsInArrears => _state.BillArrears > 0;

        public bool IsConsequenceWeek =>
            _state.ConsequenceUntilDay != GameState.ConsequenceNever && _clock.CurrentDay <= _state.ConsequenceUntilDay;

        /// <summary>1000 when clear, cfg.ConsequencePermille while in a consequence week.</summary>
        public int ConsequencePermille => IsConsequenceWeek ? _cfg.ConsequencePermille : 1000;

        /// <summary>The Bills-view button: pay CurrentTierAmount + arrears right now.
        /// Clears the consequence week immediately on success.</summary>
        public bool TryPayNow()
        {
            long due = AmountDue;
            if (due <= 0) return true;
            if (!_wallet.TrySpend(due)) return false;

            long tier = CurrentTierAmount;
            _state.BillArrears = 0;
            if (_state.ConsequenceUntilDay != GameState.ConsequenceNever)
            {
                _state.ConsequenceUntilDay = GameState.ConsequenceNever;
                ConsequenceWeekChanged?.Invoke(GameState.ConsequenceNever);
            }
            // §8: paying off early resolves whatever prompted the warning this cycle.
            _warnedThisCycle = false;
            BillPaid?.Invoke(due, tier);
            return true;
        }

        /// <summary>Called by SimulationFacade after a successful publish. A cancelled
        /// session does NOT call this -- it self-heals on the next DayAdvanced instead
        /// (§3.2, no special-casing needed since LastBillDay was never advanced).</summary>
        public void SessionEnded()
        {
            if (!_deferred) return;
            _deferred = false;
            ChargeBill(_deferredDay);
        }

        private void OnDayAdvanced(int day)
        {
            // Same formula as the public DaysUntilDue getter -- folds the old separate
            // "day < FirstBillDay" guard into one computation so the §8 warning below
            // is correct even before the very first bill is due (FirstBillDay >
            // DaysPerBillCycle configs), not just between charges.
            int nextDue = Math.Max(_cfg.FirstBillDay, _state.LastBillDay + _cfg.DaysPerBillCycle);
            int daysUntilDue = nextDue - day;

            if (daysUntilDue > 0)
            {
                // Not due yet this boundary -- §8's two-day amber warning lives here.
                if (!_warnedThisCycle && daysUntilDue <= _cfg.WarningDays && _wallet.Cash < AmountDue)
                {
                    _warnedThisCycle = true;
                    BillDueSoon?.Invoke(AmountDue, daysUntilDue);
                }
                return;
            }

            _warnedThisCycle = false; // a new cycle starts with this charge (paid or missed)

            if (_isCreationActive())
            {
                _deferred = true;
                _deferredDay = day;
                return;
            }

            ChargeBill(day);
        }

        private void ChargeBill(int day)
        {
            long tier = _cfg.TierAmountFor(_state.Followers);
            long due = tier + _state.BillArrears;

            if (_wallet.TrySpend(due))
            {
                _state.BillArrears = 0;
                bool wasConsequence = _state.ConsequenceUntilDay != GameState.ConsequenceNever;
                _state.ConsequenceUntilDay = GameState.ConsequenceNever;
                _state.LastBillDay = day;
                BillPaid?.Invoke(due, tier);
                if (wasConsequence) ConsequenceWeekChanged?.Invoke(GameState.ConsequenceNever);
            }
            else
            {
                _state.BillArrears = Math.Min(due, tier);
                _state.ConsequenceUntilDay = day + _cfg.ConsequenceDays;
                _state.LastBillDay = day;
                BillMissed?.Invoke(due, _state.BillArrears);
                ConsequenceWeekChanged?.Invoke(_state.ConsequenceUntilDay);
            }
        }
    }
}
