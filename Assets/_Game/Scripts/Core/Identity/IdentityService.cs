using System;

namespace Game.Core.Identity
{
    /// <summary>
    /// SPEC-content-identity.md §4. Wraps <see cref="UsernameRules"/> with the rename
    /// cooldown and the same-name no-op rule. TryRename evaluates, in order: (1) exact
    /// ordinal match against the current Username -&gt; Unchanged, free, no mutation; (2)
    /// cooldown -&gt; CooldownActive, no mutation; (3) full Validate -&gt; first structural/
    /// list rejection, no mutation. Only a None result mutates state and fires the event.
    /// </summary>
    public sealed class IdentityService
    {
        private readonly GameState _state;
        private readonly GameClock _clock;
        private readonly IdentityConfig _cfg;

        public string Username => _state.Username;

        public bool CanRename =>
            _state.LastUsernameChangeTick == GameState.UsernameNeverChanged
            || _clock.TotalTicks - _state.LastUsernameChangeTick >= _cfg.RenameCooldownDays * _clock.TicksPerGameDay;

        public int TicksUntilRename
        {
            get
            {
                if (CanRename) return 0;
                int cooldownTicks = _cfg.RenameCooldownDays * _clock.TicksPerGameDay;
                return cooldownTicks - (_clock.TotalTicks - _state.LastUsernameChangeTick);
            }
        }

        public int DaysUntilRename
        {
            get
            {
                int ticks = TicksUntilRename;
                if (ticks == 0) return 0;
                return (int)Math.Ceiling(ticks / (double)_clock.TicksPerGameDay);
            }
        }

        public event Action<string> UsernameChanged;

        public IdentityService(GameState state, GameClock clock, IdentityConfig cfg)
        {
            _state = state;
            _clock = clock;
            _cfg = cfg;
        }

        public UsernameRejection TryRename(string raw)
        {
            string trimmed = (raw ?? string.Empty).Trim();

            if (string.Equals(trimmed, _state.Username, StringComparison.Ordinal))
            {
                return UsernameRejection.Unchanged;
            }

            if (!CanRename)
            {
                return UsernameRejection.CooldownActive;
            }

            UsernameRejection rejection = UsernameRules.Validate(trimmed, _cfg);
            if (rejection != UsernameRejection.None) return rejection;

            _state.Username = trimmed;
            _state.LastUsernameChangeTick = _clock.TotalTicks;
            UsernameChanged?.Invoke(trimmed);
            return UsernameRejection.None;
        }
    }
}
