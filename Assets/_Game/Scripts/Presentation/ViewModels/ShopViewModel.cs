using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using Game.Presentation.Util;
using UnityEngine;

namespace Game.Presentation.ViewModels
{
    public enum ShopRowState { Owned, Affordable, Insufficient, Locked }

    /// <summary>Engine-light input row, built by UIRootController from GearSO/GearLineSO.
    /// Plain class with public fields so EditMode tests can build fixtures with Icon = null.
    /// See SPEC-shop-room.md §3.1.</summary>
    public sealed class ShopItemSource
    {
        public string GearId;
        public int Tier;
        public string DisplayName;
        public long Cost;
        public ScoreAxis Axis;
        public float BaselineBonus;
        public float VarianceDelta;
        public Sprite Icon;

        // PLAN-room-hud-v2 Phase 4 item 4: SPEC-content-gear.md §2 plan-path payload,
        // so the shop describes what a post is actually priced by today (EffortModifiers)
        // instead of the legacy ScoreAxis fields — the "mic granting Creativity"
        // screenshot drift was this copy, not the data (all 8 assets match the spec
        // grid; see impl-p4/specf-audit.md). HasEffortData=false (test fixtures /
        // hypothetical non-plan contexts) falls back to the legacy DescribeEffect copy.
        public bool HasEffortData;
        public int BonusPoints;
        public int CapBonusCreativity;
        public int CapBonusVisuals;
        public int CapBonusProduction;
        public float BaselineCreativity;
        public float BaselineVisuals;
        public float BaselineProduction;
        public int StageTickReduction;
    }

    public sealed class ShopLineSource
    {
        public string LineId;
        public string DisplayName;
        public List<ShopItemSource> Items;
    }

    public sealed class ShopRowVM
    {
        public string GearId { get; }
        public string LineId { get; }
        public int Tier { get; }
        public string DisplayName { get; }
        public string EffectText { get; }
        public string LockHint { get; }
        public long Cost { get; }
        public string PriceFormatted { get; }
        public Sprite Icon { get; }
        public ShopRowState State { get; internal set; }

        public ShopRowVM(string gearId, string lineId, int tier, string displayName, string effectText,
            string lockHint, long cost, string priceFormatted, Sprite icon)
        {
            GearId = gearId;
            LineId = lineId;
            Tier = tier;
            DisplayName = displayName;
            EffectText = effectText;
            LockHint = lockHint;
            Cost = cost;
            PriceFormatted = priceFormatted;
            Icon = icon;
        }
    }

    public sealed class ShopLineVM
    {
        public string LineId { get; }
        public string DisplayName { get; }
        public IReadOnlyList<ShopRowVM> Rows { get; }

        public ShopLineVM(string lineId, string displayName, IReadOnlyList<ShopRowVM> rows)
        {
            LineId = lineId;
            DisplayName = displayName;
            Rows = rows;
        }
    }

    /// <summary>Plain-C# ViewModel (no [CreateProperty]/dataSource — matches every existing VM
    /// in this project). See SPEC-shop-room.md §3.</summary>
    public sealed class ShopViewModel
    {
        private readonly GearService _gear;
        private readonly Wallet _wallet;
        private bool _inPurchase;

        public IReadOnlyList<ShopLineVM> Lines { get; }

        /// <summary>Raised at most once per triggering change, and ONLY if at least one row's
        /// State differs.</summary>
        public event Action StatesChanged;

        /// <summary>Raised after every TryPurchase call, whatever the result.</summary>
        public event Action<PurchaseResult, string> PurchaseAttempted;

        public ShopViewModel(IReadOnlyList<ShopLineSource> lines, GearService gear, Wallet wallet)
        {
            _gear = gear;
            _wallet = wallet;

            var lineVMs = new List<ShopLineVM>(lines.Count);
            foreach (ShopLineSource lineSource in lines)
            {
                var rows = new List<ShopRowVM>(lineSource.Items.Count);
                for (int i = 0; i < lineSource.Items.Count; i++)
                {
                    ShopItemSource item = lineSource.Items[i];
                    string lockHint = item.Tier > 1 && i > 0
                        ? "Needs " + lineSource.Items[i - 1].DisplayName
                        : "";
                    string effectText = item.HasEffortData
                        ? DescribeEffortEffect(item.BonusPoints, item.CapBonusCreativity, item.CapBonusVisuals,
                            item.CapBonusProduction, item.BaselineCreativity, item.BaselineVisuals,
                            item.BaselineProduction, item.StageTickReduction)
                        : DescribeEffect(item.Axis, item.BaselineBonus, item.VarianceDelta);
                    string priceFormatted = "$" + NumberFormatter.FormatExact(item.Cost);

                    rows.Add(new ShopRowVM(item.GearId, lineSource.LineId, item.Tier, item.DisplayName,
                        effectText, lockHint, item.Cost, priceFormatted, item.Icon));
                }

                lineVMs.Add(new ShopLineVM(lineSource.LineId, lineSource.DisplayName, rows));
            }

            Lines = lineVMs;

            InitializeStates();

            _wallet.CashChanged += OnCashChanged;
            _gear.GearPurchased += OnGearPurchased;
        }

        public PurchaseResult TryPurchase(string gearId)
        {
            _inPurchase = true;
            PurchaseResult result;
            try
            {
                result = _gear.TryPurchase(gearId);
            }
            finally
            {
                _inPurchase = false;
            }

            RecomputeStates();
            PurchaseAttempted?.Invoke(result, gearId);
            return result;
        }

        public void Dispose()
        {
            _wallet.CashChanged -= OnCashChanged;
            _gear.GearPurchased -= OnGearPurchased;
        }

        private void OnCashChanged(long total, long delta)
        {
            if (_inPurchase) return;
            RecomputeStates();
        }

        private void OnGearPurchased(GearDef def)
        {
            if (_inPurchase) return;
            RecomputeStates();
        }

        private void InitializeStates()
        {
            foreach (ShopLineVM line in Lines)
            {
                int ownedTier = _gear.OwnedTier(line.LineId);
                foreach (ShopRowVM row in line.Rows)
                {
                    row.State = ResolveState(_gear.IsOwned(row.GearId), ownedTier, row.Tier, row.Cost, _wallet.Cash);
                }
            }
        }

        private void RecomputeStates()
        {
            bool changed = false;
            foreach (ShopLineVM line in Lines)
            {
                int ownedTier = _gear.OwnedTier(line.LineId);
                foreach (ShopRowVM row in line.Rows)
                {
                    ShopRowState next = ResolveState(_gear.IsOwned(row.GearId), ownedTier, row.Tier, row.Cost, _wallet.Cash);
                    if (next != row.State)
                    {
                        row.State = next;
                        changed = true;
                    }
                }
            }

            if (changed) StatesChanged?.Invoke();
        }

        /// <summary>Mirrors GearService.TryPurchase's order 2->3->4 (SPEC-shop-room.md §3.3).</summary>
        public static ShopRowState ResolveState(bool owned, int ownedTierInLine, int tier, long cost, long cash)
        {
            if (owned) return ShopRowState.Owned;
            if (tier > 1 && ownedTierInLine != tier - 1) return ShopRowState.Locked;
            if (cash < cost) return ShopRowState.Insufficient;
            return ShopRowState.Affordable;
        }

        /// <summary>SPEC-shop-room.md §3.2 — ASCII separator only (monogram font glyph coverage
        /// of middle-dot/em-dash is unverified). LEGACY path copy (ScoreAxis/triangular draw);
        /// retained untouched per SPEC-content-gear.md §7 — its worked-value test pins stand.</summary>
        public static string DescribeEffect(ScoreAxis axis, float baselineBonus, float varianceDelta)
        {
            string axisName = axis == ScoreAxis.Creativity ? "Creativity" : "Visuals";
            string text = "+" + baselineBonus.ToString("0.0", CultureInfo.InvariantCulture) + " " + axisName;
            if (varianceDelta < 0f) text += ", steadier scores";
            return text;
        }

        /// <summary>PLAN-room-hud-v2 Phase 4 item 4: plan-path effect copy from the
        /// SPEC-content-gear.md §2 EffortModifiers grid (mic → Production, ring light/
        /// phone → Visuals, pc → Creativity + editing speed). Engagement and Freshness
        /// are never touched by gear (spec §2/§5) so they take no parameters here.
        /// ASCII separators only (same font caveat as DescribeEffect); worked values
        /// for all 8 items pinned in CreationStageLabelsTests.</summary>
        public static string DescribeEffortEffect(int bonusPoints, int capCreativity, int capVisuals,
            int capProduction, float baselineCreativity, float baselineVisuals, float baselineProduction,
            int stageTickReduction)
        {
            var parts = new List<string>(4);
            if (bonusPoints > 0) parts.Add("+" + bonusPoints + " effort");
            AppendEffortCategory(parts, "Creativity", capCreativity, baselineCreativity);
            AppendEffortCategory(parts, "Visuals", capVisuals, baselineVisuals);
            AppendEffortCategory(parts, "Production", capProduction, baselineProduction);
            if (stageTickReduction == 1) parts.Add("Polish costs no hours");
            else if (stageTickReduction >= 2) parts.Add("Polish+Production cost no hours");
            return string.Join(", ", parts);
        }

        private static void AppendEffortCategory(List<string> parts, string name, int cap, float baseline)
        {
            string b = baseline.ToString("0.0", CultureInfo.InvariantCulture);
            if (baseline > 0f && cap > 0) parts.Add(name + " +" + b + " (cap +" + cap + ")");
            else if (baseline > 0f) parts.Add(name + " +" + b);
            else if (cap > 0) parts.Add(name + " cap +" + cap);
        }
    }
}
