using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>SPEC-milestones.md §4.2/§4.3: owns claim state, the pending
    /// celebration slot, and the current title. Constructed by SimulationFacade
    /// (opt-in, exactly like Events) — the ctor's reconciliation pass is what
    /// makes a migrated v3 save (or a designer-added retroactive milestone) safe: it
    /// silently back-claims anything already crossed, with no cash and no event.</summary>
    public sealed class MilestoneService
    {
        private readonly GameState _state;
        private readonly MilestoneCatalog _catalog;
        private readonly Wallet _wallet;

        public IReadOnlyList<string> ClaimedIds => _state.ClaimedMilestoneIds;

        /// <summary>Null when "" OR unknown id (defensive — mirrors EventService.Pending).</summary>
        public MilestoneDef Pending
        {
            get
            {
                if (string.IsNullOrEmpty(_state.PendingMilestoneId)) return null;
                _catalog.TryGet(_state.PendingMilestoneId, out MilestoneDef def);
                return def;
            }
        }

        public bool HasPending => !string.IsNullOrEmpty(_state.PendingMilestoneId);

        /// <summary>Highest-threshold CLAIMED def, null if none.</summary>
        public MilestoneDef CurrentTitleMilestone
        {
            get
            {
                MilestoneDef highest = null;
                foreach (MilestoneDef def in _catalog.All)
                {
                    if (IsClaimed(def.Id)) highest = def;
                }
                return highest;
            }
        }

        public string CurrentTitle => CurrentTitleMilestone?.Title ?? "";

        public event Action<MilestoneDef, long> MilestoneClaimed;
        public event Action<MilestoneDef> PendingCelebrationChanged;

        public MilestoneService(GameState state, MilestoneCatalog catalog, Wallet wallet)
        {
            _state = state;
            _catalog = catalog;
            _wallet = wallet;

            Reconcile();
        }

        public bool IsClaimed(string id) => _state.ClaimedMilestoneIds.Contains(id);

        /// <summary>§4.3: for every catalog milestone with Threshold &lt;= current
        /// followers that is not already claimed — add the id, silently. No cash, no
        /// MilestoneClaimed, no pending change. Runs once, at construction.</summary>
        private void Reconcile()
        {
            foreach (MilestoneDef def in _catalog.All)
            {
                if (def.FollowerThreshold > _state.Followers) break;
                if (IsClaimed(def.Id)) continue;
                _state.ClaimedMilestoneIds.Add(def.Id);
            }
        }

        /// <summary>§4.2: claims every catalog milestone with Threshold &lt;= followers
        /// that is not already claimed, ascending; credits each CashBonus; assigns the
        /// pending slot to the HIGHEST claimed this call (assignment, never
        /// accumulation — the SPEC-events.md F4 boost precedent). Never mutates
        /// followers. Returns the number claimed.</summary>
        public int Evaluate(int followers)
        {
            int claimed = 0;
            MilestoneDef pendingDef = null;
            bool pendingChanged = false;

            foreach (MilestoneDef def in _catalog.All)
            {
                if (def.FollowerThreshold > followers) break;
                if (IsClaimed(def.Id)) continue;

                _state.ClaimedMilestoneIds.Add(def.Id);

                long credited = def.CashBonus;
                if (credited > 0) _wallet.Credit(credited);

                MilestoneClaimed?.Invoke(def, credited);

                if (pendingDef == null || def.FollowerThreshold > pendingDef.FollowerThreshold)
                {
                    pendingDef = def;
                    _state.PendingMilestoneId = def.Id;
                    pendingChanged = true;
                }

                claimed++;
            }

            if (pendingChanged) PendingCelebrationChanged?.Invoke(Pending);
            return claimed;
        }

        public void ClearPending()
        {
            _state.PendingMilestoneId = "";
        }

        /// <summary>Gate-evidence/debug hook (DebugForce* precedent): forces the
        /// pending slot directly, bypassing thresholds entirely.</summary>
        public void DebugForcePending(string milestoneId)
        {
            _state.PendingMilestoneId = milestoneId;
            PendingCelebrationChanged?.Invoke(Pending);
        }
    }
}
