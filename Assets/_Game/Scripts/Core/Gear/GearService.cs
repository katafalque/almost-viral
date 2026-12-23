using System;
using System.Collections.Generic;
using Game.Core.Creation;

namespace Game.Core
{
    /// <summary>See SPEC-money-gear.md §6 for the exact TryPurchase transaction order and
    /// SPEC-content-gear.md §5 for the appended CurrentEffortModifiers/EffortModifiersChanged
    /// pair (plan path).</summary>
    public sealed class GearService
    {
        private readonly GameState _state;
        private readonly GearCatalog _catalog;
        private readonly Wallet _wallet;

        public event Action<GearDef> GearPurchased;
        public event Action<ScoreModifiers> ModifiersChanged;

        /// <summary>SPEC-content-gear.md §5: appended event, fired after ModifiersChanged
        /// on a successful purchase. Pinned order: CashChanged -> GearPurchased ->
        /// ModifiersChanged -> EffortModifiersChanged.</summary>
        public event Action<EffortModifiers> EffortModifiersChanged;

        public GearService(GameState state, GearCatalog catalog, Wallet wallet)
        {
            _state = state;
            _catalog = catalog;
            _wallet = wallet;
            CurrentModifiers = GearEffects.Aggregate(_state.OwnedGearIds, _catalog);
            CurrentEffortModifiers = GearEffects.AggregateEffort(_state.OwnedGearIds, _catalog);
        }

        /// <summary>Sorted ascending.</summary>
        public IReadOnlyList<string> OwnedIds => _state.OwnedGearIds;

        public bool IsOwned(string gearId) => _state.OwnedGearIds.Contains(gearId);

        /// <summary>0 == stock (nothing owned in this line).</summary>
        public int OwnedTier(string lineId)
        {
            int highest = 0;
            foreach (string id in _state.OwnedGearIds)
            {
                if (_catalog.TryGet(id, out GearDef def) && def.LineId == lineId && def.Tier > highest)
                {
                    highest = def.Tier;
                }
            }
            return highest;
        }

        /// <summary>Cached; recomputed only on ownership change.</summary>
        public ScoreModifiers CurrentModifiers { get; private set; }

        /// <summary>SPEC-content-gear.md §5: cached; recomputed only on ownership change,
        /// exactly like CurrentModifiers.</summary>
        public EffortModifiers CurrentEffortModifiers { get; private set; }

        /// <summary>
        /// Exact order, no partial mutation on any failure path (SPEC-money-gear.md §6):
        /// 1) unknown id -> UnknownGear. 2) already owned -> AlreadyOwned (idempotent, no
        /// cash spent, no event). 3) tier gap -> PrerequisiteMissing. 4) can't afford ->
        /// InsufficientFunds. 5) spend -> insert id (ascending sort) -> recompute
        /// modifiers -> Success. Event order on success: CashChanged (inside TrySpend)
        /// -> GearPurchased -> ModifiersChanged.
        /// </summary>
        public PurchaseResult TryPurchase(string gearId)
        {
            if (!_catalog.TryGet(gearId, out GearDef def)) return PurchaseResult.UnknownGear;
            if (IsOwned(gearId)) return PurchaseResult.AlreadyOwned;
            if (def.Tier > 1 && OwnedTier(def.LineId) != def.Tier - 1) return PurchaseResult.PrerequisiteMissing;
            if (_wallet.Cash < def.Cost) return PurchaseResult.InsufficientFunds;

            if (!_wallet.TrySpend(def.Cost)) return PurchaseResult.InsufficientFunds;

            InsertSorted(gearId);
            CurrentModifiers = GearEffects.Aggregate(_state.OwnedGearIds, _catalog);
            CurrentEffortModifiers = GearEffects.AggregateEffort(_state.OwnedGearIds, _catalog);

            GearPurchased?.Invoke(def);
            ModifiersChanged?.Invoke(CurrentModifiers);
            EffortModifiersChanged?.Invoke(CurrentEffortModifiers);

            return PurchaseResult.Success;
        }

        private void InsertSorted(string gearId)
        {
            List<string> ids = _state.OwnedGearIds;
            int i = 0;
            while (i < ids.Count && string.CompareOrdinal(ids[i], gearId) < 0) i++;
            ids.Insert(i, gearId);
        }
    }
}
