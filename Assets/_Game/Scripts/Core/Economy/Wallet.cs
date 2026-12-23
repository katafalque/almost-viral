using System;

namespace Game.Core
{
    /// <summary>
    /// Thin, event-raising view over GameState.Cash — one source of truth, saved for
    /// free. See SPEC-money-gear.md §6.
    /// </summary>
    public sealed class Wallet
    {
        private readonly GameState _state;

        public Wallet(GameState state)
        {
            _state = state;
        }

        public long Cash => _state.Cash;

        /// <summary>newTotal, delta (delta may be negative).</summary>
        public event Action<long, long> CashChanged;

        /// <summary>amount must be &gt;= 0; 0 is a silent no-op (no event raised).</summary>
        public void Credit(long amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Credit amount must be >= 0.");
            if (amount == 0) return;

            _state.Cash += amount;
            CashChanged?.Invoke(_state.Cash, amount);
        }

        /// <summary>Returns false (no mutation, no event) if amount &lt; 0 or amount &gt; Cash.</summary>
        public bool TrySpend(long amount)
        {
            if (amount < 0 || amount > _state.Cash) return false;
            if (amount == 0) return true;

            _state.Cash -= amount;
            CashChanged?.Invoke(_state.Cash, -amount);
            return true;
        }
    }
}
