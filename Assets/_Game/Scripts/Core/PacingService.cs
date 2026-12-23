using System;

namespace Game.Core
{
    /// <summary>
    /// SPEC-content-pacing.md §4/§6. Owns the creation-session tick cost and the rolling
    /// burnout window. ApplyBurnout is pure integer/double arithmetic — draws zero RNG
    /// (test B9), and PostsInBurnoutWindow reads only PublishTickAbsolute (already saved),
    /// so it reconstructs identically after an offline catch-up with no new state.
    /// </summary>
    public sealed class PacingService
    {
        private readonly GameState _state;
        private readonly GameClock _clock;
        private readonly DayCycleConfig _cfg;

        public PacingService(GameState state, GameClock clock, DayCycleConfig cfg)
        {
            _state = state;
            _clock = clock;
            _cfg = cfg;
        }

        public int CreationTicksTotal
        {
            get
            {
                int total = 0;
                foreach (int t in _cfg.CreationStageTicks) total += t;
                return total;
            }
        }

        public int TicksForStage(int stageIndex) => _cfg.CreationStageTicks[stageIndex];

        /// <summary>clock.AdvanceTicks(effective ticks for stage i); returns the ticks
        /// actually advanced (AdvanceTicks ignores IsPaused by design, so stage commits
        /// work while the Create modal has paused the clock for real-time purposes).
        /// SPEC-content-gear.md §7: tickReduction is an appended-optional param (default
        /// 0, byte-identical to the pre-Spec-F behavior) sourced by the caller from
        /// GearService.CurrentEffortModifiers.StageTickReduction; the effective per-stage
        /// tick count is Game.Core.Creation.CreationTicks.EffectiveStageTicks(baseTicks,
        /// reduction) -- reduction is applied from the LAST stage backward and never to
        /// Concept (index 0).</summary>
        public int AdvanceStage(int stageIndex, int tickReduction = 0)
        {
            int before = _clock.TotalTicks;
            int[] effective = Game.Core.Creation.CreationTicks.EffectiveStageTicks(_cfg.CreationStageTicks, tickReduction);
            _clock.AdvanceTicks(effective[stageIndex]);
            int advanced = _clock.TotalTicks - before;
            BurnoutStateChanged?.Invoke(PostsInBurnoutWindow, NextPostScorePermille);
            return advanced;
        }

        /// <summary>k = count of already-published posts inside the rolling
        /// BurnoutWindowTicks window, evaluated at the CURRENT clock tick. Rolling, not
        /// calendar — this is what defeats the "start late so it publishes at 00:00"
        /// exploit (test B21).</summary>
        public int PostsInBurnoutWindow
        {
            get
            {
                int k = 0;
                int now = _clock.TotalTicks;
                foreach (ContentPiece p in _state.Posts)
                {
                    if (now - p.PublishTickAbsolute < _cfg.BurnoutWindowTicks) k++;
                }
                return k;
            }
        }

        public int NextPostScorePermille
        {
            get
            {
                int[] table = _cfg.BurnoutScorePermille;
                if (table == null || table.Length == 0) return 1000;
                int k = PostsInBurnoutWindow;
                int idx = k < table.Length ? k : table.Length - 1;
                return table[idx];
            }
        }

        public bool IsBurnoutNext => NextPostScorePermille < 1000;

        /// <summary>Ticks until the oldest post currently inside the window ages out of
        /// it (k returns to 0). 0 when k == 0 already.</summary>
        public int TicksUntilFresh
        {
            get
            {
                int now = _clock.TotalTicks;
                int minRemaining = int.MaxValue;
                foreach (ContentPiece p in _state.Posts)
                {
                    int age = now - p.PublishTickAbsolute;
                    if (age < _cfg.BurnoutWindowTicks)
                    {
                        int remaining = _cfg.BurnoutWindowTicks - age;
                        if (remaining < minRemaining) minRemaining = remaining;
                    }
                }
                return minRemaining == int.MaxValue ? 0 : minRemaining;
            }
        }

        /// <summary>Fired at stage-commit boundaries (the moments k can actually change).
        /// No HUD subscriber exists in this dispatch (Phase 4 scope) — declared now so the
        /// wiring is a zero-Core-change addition later.</summary>
        public event Action<int, int> BurnoutStateChanged;

        /// <summary>S_eff = max(minSum, round_half_away(rawScoreSum * permille / 1000.0)).
        /// Pure; consumes zero RNG.</summary>
        public static int ApplyBurnout(int rawScoreSum, int permille, int minSum)
        {
            double scaled = rawScoreSum * permille / 1000.0;
            int rounded = (int)MathUtil.RoundHalfAway(scaled);
            return Math.Max(minSum, rounded);
        }
    }
}
