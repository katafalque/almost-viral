using System;

namespace Game.Core
{
    /// <summary>SPEC-events.md §1.3/§7: owns the single pending-event slot, the cooldown,
    /// and choice resolution. Constructed by SimulationFacade and subscribes
    /// clock.DayAdvanced LAST (pinned construction order, test 25b) so a day
    /// boundary always observes TrendChanged -> facade.DayAdvanced -> EventRaised, in
    /// that order.</summary>
    public sealed class EventService
    {
        private readonly GameState _state;
        private readonly EventCatalog _catalog;
        private readonly EventConfig _cfg;
        private readonly GameClock _clock;

        /// <summary>Null when none pending, or when the pending id is unknown (defensive —
        /// a repaired/corrupt catalog can never NRE a subscriber).</summary>
        public EventDef Pending
        {
            get
            {
                if (string.IsNullOrEmpty(_state.PendingEventId)) return null;
                _catalog.TryGet(_state.PendingEventId, out EventDef def);
                return def;
            }
        }

        public bool HasPending => !string.IsNullOrEmpty(_state.PendingEventId);
        public int NextPostReachBonusPercent => _state.NextPostReachBonusPercent;
        public double NextPostReachMultiplier => 1.0 + _state.NextPostReachBonusPercent / 100.0;

        public event Action<EventDef> EventRaised;
        public event Action<EventDef, int, EventEffects> EventResolved; // def, choiceIndex, APPLIED effects
        public event Action<double> NextPostModifierChanged;
        public event Action<int, int> FollowersChanged; // newTotal, delta — forwarded by the facade

        public EventService(GameState state, EventCatalog catalog, EventConfig cfg, GameClock clock)
        {
            _state = state;
            _catalog = catalog;
            _cfg = cfg;
            _clock = clock;

            clock.DayAdvanced += OnDayAdvanced;
        }

        private void OnDayAdvanced(int absoluteDay) => Roll(EventTrigger.OnDayChange, absoluteDay);

        /// <summary>Deviation from spec §7's literal "internal": Game.Core has no
        /// InternalsVisibleTo to Game.Tests, and EventServiceTests (§10 tests 9-18)
        /// exercises EventService directly (not through SimulationFacade) per the
        /// spec's own fixture list — internal would make those tests uncompileable.
        /// Public, same as every other SimulationFacade-callable method here.</summary>
        public void OnPostPublished(int postIndex) => Roll(EventTrigger.AfterPublish, postIndex);

        private void Roll(EventTrigger trigger, int key)
        {
            if (!string.IsNullOrEmpty(_state.PendingEventId)) return; // slot occupied
            if (_state.LastEventTick != GameState.EventTickNever &&
                _clock.TotalTicks - _state.LastEventTick < _cfg.MinTicksBetweenEvents) return; // cooldown

            EventDef def = EventSelector.Roll(_state.Seed, trigger, key, _catalog.All, _cfg, _state.Followers, _state.RecentEventIds);
            if (def == null) return;

            _state.PendingEventId = def.Id;
            EventRaised?.Invoke(def);
        }

        /// <summary>Out-of-range index (&lt; 0 or &gt;= Choices.Count) resolves with
        /// SkipChoiceIndex (test 18). Order: followers -&gt; next-post modifier
        /// -&gt; EventResolved (§3.2). Applied deltas are post-clamp, actual values.</summary>
        public void Resolve(int choiceIndex)
        {
            EventDef def = Pending;
            if (def == null)
            {
                _state.PendingEventId = ""; // defensive: unknown/missing id, just clear
                return;
            }

            int idx = choiceIndex >= 0 && choiceIndex < def.Choices.Count ? choiceIndex : def.SkipChoiceIndex;
            EventChoiceDef choice = def.Choices[idx];
            EventEffects raw = choice.Effects;

            int followersApplied = 0;
            if (raw.FollowersDelta != 0)
            {
                int before = _state.Followers;
                int after = Math.Max(0, before + raw.FollowersDelta);
                followersApplied = after - before;
                _state.Followers = after;
                if (followersApplied != 0) FollowersChanged?.Invoke(after, followersApplied);
            }

            int boostApplied = 0;
            if (raw.NextPostReachBonusPercent != 0)
            {
                int clamped = Math.Max(GameState.BoostPercentMin, Math.Min(GameState.BoostPercentMax, raw.NextPostReachBonusPercent));
                _state.NextPostReachBonusPercent = clamped;
                boostApplied = clamped;
                NextPostModifierChanged?.Invoke(1.0 + clamped / 100.0);
            }

            var applied = new EventEffects(followersApplied, boostApplied);

            _state.PendingEventId = "";
            _state.LastEventTick = _clock.TotalTicks;
            PushRecent(def.Id);

            EventResolved?.Invoke(def, idx, applied);
        }

        public void Skip()
        {
            EventDef def = Pending;
            if (def == null) return;
            Resolve(def.SkipChoiceIndex);
        }

        /// <summary>Returns the multiplier (1.0 when none pending) and resets the state to
        /// 0% — one-shot, consumed exactly once per published post (SimulationFacade
        /// calls this AFTER the u5 draw, exactly once, and never on a blocked attempt).</summary>
        public double ConsumeNextPostMultiplier()
        {
            double mult = 1.0 + _state.NextPostReachBonusPercent / 100.0;
            if (_state.NextPostReachBonusPercent != 0)
            {
                _state.NextPostReachBonusPercent = 0;
                NextPostModifierChanged?.Invoke(1.0);
            }
            return mult;
        }

        /// <summary>Gate-evidence/debug hook (DebugForce* precedent): forces the pending
        /// slot directly, bypassing the roll's chance/cooldown/eligibility. No-op if a
        /// slot is already occupied or the id is unknown.</summary>
        public void DebugForceRaise(string eventId)
        {
            if (!string.IsNullOrEmpty(_state.PendingEventId)) return;
            if (!_catalog.TryGet(eventId, out EventDef def)) return;

            _state.PendingEventId = def.Id;
            EventRaised?.Invoke(def);
        }

        private void PushRecent(string id)
        {
            _state.RecentEventIds.Insert(0, id);
            if (_state.RecentEventIds.Count > _cfg.EventHistoryLength)
            {
                _state.RecentEventIds.RemoveRange(_cfg.EventHistoryLength, _state.RecentEventIds.Count - _cfg.EventHistoryLength);
            }
        }
    }
}
