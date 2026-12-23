using System;
using System.Collections.Generic;

namespace Game.Core.Economy
{
    /// <summary>SPEC-economy-income.md §2.4/§6. All deterministic -- zero RNG draws
    /// anywhere in this class (F-B7). R4 (SPEC-economy-time.md §5.4, binding amendment):
    /// the daily-cap counter is charged BEFORE clock.AdvanceTicks, and reset only by
    /// DayRolloverService on DayAdvanced -- there is no lazy-reset branch here.</summary>
    public sealed class HustleService
    {
        private readonly GameState _state;
        private readonly GameClock _clock;
        private readonly Wallet _wallet;
        private readonly HustleCatalog _catalog;
        private readonly HustleConfig _cfg;
        private readonly Func<bool> _isCreationActive;

        /// <summary>def, paid, flavorIndex.</summary>
        public event Action<HustleDef, long, int> HustleWorked;

        public HustleService(GameState state, GameClock clock, Wallet wallet, HustleCatalog catalog,
            HustleConfig cfg, Func<bool> isCreationActive)
        {
            _state = state;
            _clock = clock;
            _wallet = wallet;
            _catalog = catalog;
            _cfg = cfg;
            _isCreationActive = isCreationActive ?? (() => false);
        }

        /// <summary>Hustles inside the current follower window with at least one use
        /// remaining. Does NOT filter on the daily cap -- see TicksRemainingToday.</summary>
        public IReadOnlyList<HustleDef> Available
        {
            get
            {
                var list = new List<HustleDef>();
                foreach (HustleDef def in _catalog.All)
                {
                    if (def.MinFollowers > 0 && _state.Followers < def.MinFollowers) continue;
                    if (def.MaxFollowers > 0 && _state.Followers > def.MaxFollowers) continue;
                    if (UsesRemaining(def.Id) <= 0) continue;
                    list.Add(def);
                }
                return list;
            }
        }

        public int TicksRemainingToday
        {
            get
            {
                int remaining = _cfg.MaxTicksPerDay - _state.HustleTicksUsedToday;
                return remaining < 0 ? 0 : remaining;
            }
        }

        /// <summary>The pay the NEXT successful TryWork(hustleId) would credit -- the
        /// next rung of the ladder, or the flat Pay.</summary>
        public long PayFor(string hustleId)
        {
            if (!_catalog.TryGet(hustleId, out HustleDef def)) return 0;
            int usesSoFar = FindRecord(hustleId)?.Uses ?? 0;
            if (def.PayLadder.Length > 0)
            {
                int idx = usesSoFar < def.PayLadder.Length ? usesSoFar : def.PayLadder.Length - 1;
                return def.PayLadder[idx];
            }
            return def.Pay;
        }

        /// <summary>int.MaxValue when the hustle is unlimited (MaxUses == 0).</summary>
        public int UsesRemaining(string hustleId)
        {
            if (!_catalog.TryGet(hustleId, out HustleDef def)) return 0;
            if (def.MaxUses <= 0) return int.MaxValue;
            int used = FindRecord(hustleId)?.Uses ?? 0;
            int remaining = def.MaxUses - used;
            return remaining < 0 ? 0 : remaining;
        }

        public HustleResult TryWork(string hustleId)
        {
            if (_isCreationActive())
            {
                return new HustleResult(false, HustleBlockReason.CreationInProgress, 0, 0, -1);
            }
            if (!_catalog.TryGet(hustleId, out HustleDef def))
            {
                return new HustleResult(false, HustleBlockReason.UnknownHustle, 0, 0, -1);
            }
            if (def.MinFollowers > 0 && _state.Followers < def.MinFollowers)
            {
                return new HustleResult(false, HustleBlockReason.FollowerWindow, 0, 0, -1);
            }
            if (def.MaxFollowers > 0 && _state.Followers > def.MaxFollowers)
            {
                return new HustleResult(false, HustleBlockReason.FollowerWindow, 0, 0, -1);
            }
            if (UsesRemaining(hustleId) <= 0)
            {
                return new HustleResult(false, HustleBlockReason.Exhausted, 0, 0, -1);
            }
            if (_state.HustleTicksUsedToday + def.Ticks > _cfg.MaxTicksPerDay)
            {
                return new HustleResult(false, HustleBlockReason.DailyCapReached, 0, 0, -1);
            }

            long pay = PayFor(hustleId);

            // R4: charge the daily-cap counter BEFORE advancing ticks, so a shift that
            // spills into the next day still counts against the day it started (Spec B
            // test 4). "Time first, money second" (§2.4): ticks advance, THEN pay is
            // credited -- any post-day boundary crossed during the shift is paid out
            // before the wage.
            _state.HustleTicksUsedToday += def.Ticks;
            _clock.AdvanceTicks(def.Ticks);

            HustleRecord record = GetOrCreateRecord(hustleId);
            int flavorIndex = record.FlavorIndex;
            record.Uses++;
            record.FlavorIndex = def.FlavorLineCount > 0 ? (record.FlavorIndex + 1) % def.FlavorLineCount : 0;

            _wallet.Credit(pay);

            HustleWorked?.Invoke(def, pay, flavorIndex);
            return new HustleResult(true, HustleBlockReason.None, pay, def.Ticks, flavorIndex);
        }

        private HustleRecord FindRecord(string id)
        {
            foreach (HustleRecord r in _state.Hustles)
            {
                if (r.Id == id) return r;
            }
            return null;
        }

        private HustleRecord GetOrCreateRecord(string id)
        {
            HustleRecord r = FindRecord(id);
            if (r == null)
            {
                r = new HustleRecord { Id = id, Uses = 0, FlavorIndex = 0 };
                _state.Hustles.Add(r);
            }
            return r;
        }
    }
}
