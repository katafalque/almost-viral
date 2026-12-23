using System;
using System.Collections.Generic;
using Game.Core;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Gear shop modal (scrim + bottom sheet, SPEC-shop-room.md §5). Rows are built
    /// programmatically per line/tier — the exact TopicSelectScreenView pattern, since
    /// per-item shop data cannot live in UXML. Zero game logic: state text/classes come
    /// straight from <see cref="ShopViewModel"/>; the only local state is the single
    /// active row shake (§6 J3).
    /// </summary>
    public sealed class ShopScreenView
    {
        private readonly VisualElement _root;
        private readonly VisualElement _scrim;
        private readonly ScrollView _linesContainer;
        private readonly Button _closeButton;

        private readonly Dictionary<string, VisualElement> _rowElementsByGearId = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, ShopRowVM> _rowVmsByGearId = new Dictionary<string, ShopRowVM>();

        private ShopViewModel _vm;
        private VisualElement _shakeRow;
        private float _shakeElapsed;

        public event Action BackClicked;

        public ShopScreenView(VisualElement root)
        {
            _root = root;
            _scrim = root.Q<VisualElement>("scrim");
            _linesContainer = root.Q<ScrollView>("shop-lines");
            _closeButton = root.Q<Button>("close-button");

            _closeButton.clicked += () => BackClicked?.Invoke();
            _scrim.RegisterCallback<ClickEvent>(_ => BackClicked?.Invoke());

            // SPEC-ui-layout-v2.md §11 step 7: Shop is always entered as a persistent
            // tab now (the old floating SHOP button + transient-modal Close flow is
            // gone) — permanently tab-mode from construction.
            SetChromeVisible(true);
        }

        /// <summary>SPEC-ui-layout-v2.md §11 step 7/§13 hazard checklist: in tab mode,
        /// hides the Close button (nav-tab taps are how you leave now) and neuters the
        /// scrim (PickingMode.Ignore — decorative dim only) so a stray tap doesn't back
        /// out of the tab. BackClicked stays wired on both (harmless when unreachable) —
        /// matches the documented Shop-scrim-tap -&gt; GoToTab(Home) transition for a
        /// possible future non-tab context.</summary>
        public void SetChromeVisible(bool tabMode)
        {
            _closeButton.style.display = tabMode ? DisplayStyle.None : DisplayStyle.Flex;
            _scrim.pickingMode = tabMode ? PickingMode.Ignore : PickingMode.Position;
        }

        public void Bind(ShopViewModel vm)
        {
            _vm = vm;
            _vm.StatesChanged += OnStatesChanged;
            _vm.PurchaseAttempted += OnPurchaseAttempted;
            BuildRows();
        }

        /// <summary>Disposes the VM's event subscriptions — called from ShopFlowState.Exit() so
        /// no shop visit leaks a Wallet.CashChanged/GearService.GearPurchased subscription.</summary>
        public void Unbind()
        {
            if (_vm == null) return;

            _vm.StatesChanged -= OnStatesChanged;
            _vm.PurchaseAttempted -= OnPurchaseAttempted;
            _vm.Dispose();
            _vm = null;

            _rowElementsByGearId.Clear();
            _rowVmsByGearId.Clear();
            _shakeRow = null;
        }

        private void BuildRows()
        {
            _linesContainer.Clear();
            _rowElementsByGearId.Clear();
            _rowVmsByGearId.Clear();

            foreach (ShopLineVM line in _vm.Lines)
            {
                var lineContainer = new VisualElement();
                lineContainer.AddToClassList("shop-line");

                var header = new Label(line.DisplayName);
                header.AddToClassList("section-label");
                header.AddToClassList("shop-line__header");
                lineContainer.Add(header);

                foreach (ShopRowVM row in line.Rows)
                {
                    VisualElement rowEl = BuildRow(row);
                    lineContainer.Add(rowEl);
                    _rowElementsByGearId[row.GearId] = rowEl;
                    _rowVmsByGearId[row.GearId] = row;
                }

                _linesContainer.Add(lineContainer);
            }
        }

        private VisualElement BuildRow(ShopRowVM row)
        {
            var rowEl = new VisualElement();
            rowEl.AddToClassList("shop-row");
            rowEl.AddToClassList("row-pressable");
            rowEl.AddToClassList("hairline-bottom");

            var icon = new VisualElement();
            icon.AddToClassList("icon-16");
            icon.AddToClassList("shop-row__icon");
            icon.pickingMode = PickingMode.Ignore;
            if (row.Icon != null) icon.style.backgroundImage = new StyleBackground(row.Icon);
            rowEl.Add(icon);

            var body = new VisualElement();
            body.AddToClassList("shop-row__body");
            body.pickingMode = PickingMode.Ignore;

            var name = new Label(row.DisplayName);
            name.AddToClassList("shop-row__name");
            name.pickingMode = PickingMode.Ignore;
            body.Add(name);

            var effect = new Label();
            effect.AddToClassList("shop-row__effect");
            effect.pickingMode = PickingMode.Ignore;
            body.Add(effect);

            rowEl.Add(body);

            var state = new Label();
            state.AddToClassList("shop-row__state");
            state.pickingMode = PickingMode.Ignore;
            rowEl.Add(state);

            ApplyRowState(rowEl, row);

            string gearId = row.GearId;
            rowEl.RegisterCallback<ClickEvent>(_ => _vm.TryPurchase(gearId));

            return rowEl;
        }

        /// <summary>SPEC-shop-room.md §5.2: state modifier class (none for Affordable);
        /// .shop-row__effect text = LockHint when Locked, else EffectText; .shop-row__state
        /// text = "OWNED" when Owned, else PriceFormatted.</summary>
        private static void ApplyRowState(VisualElement rowEl, ShopRowVM row)
        {
            rowEl.RemoveFromClassList("shop-row--owned");
            rowEl.RemoveFromClassList("shop-row--insufficient");
            rowEl.RemoveFromClassList("shop-row--locked");

            switch (row.State)
            {
                case ShopRowState.Owned: rowEl.AddToClassList("shop-row--owned"); break;
                case ShopRowState.Insufficient: rowEl.AddToClassList("shop-row--insufficient"); break;
                case ShopRowState.Locked: rowEl.AddToClassList("shop-row--locked"); break;
            }

            rowEl.Q<Label>(className: "shop-row__effect").text = row.State == ShopRowState.Locked ? row.LockHint : row.EffectText;
            rowEl.Q<Label>(className: "shop-row__state").text = row.State == ShopRowState.Owned ? "OWNED" : row.PriceFormatted;
        }

        private void OnStatesChanged()
        {
            foreach (KeyValuePair<string, VisualElement> kv in _rowElementsByGearId)
            {
                ApplyRowState(kv.Value, _rowVmsByGearId[kv.Key]);
            }
        }

        /// <summary>SPEC-shop-room.md §5.4. Success needs no code here — the room prop swap +
        /// sparkle is UIRootController.OnGearPurchased (subscribed on GearService directly, §4.6)
        /// and the cash pulse is HudBarView (free, §6 J1).</summary>
        private void OnPurchaseAttempted(PurchaseResult result, string gearId)
        {
            if (result == PurchaseResult.InsufficientFunds || result == PurchaseResult.PrerequisiteMissing)
            {
                if (_rowElementsByGearId.TryGetValue(gearId, out VisualElement rowEl))
                {
                    if (_shakeRow != null && _shakeRow != rowEl) _shakeRow.style.translate = default;
                    _shakeRow = rowEl;
                    _shakeElapsed = 0f;
                }
            }
            else if (result == PurchaseResult.UnknownGear)
            {
                Debug.LogWarning($"[Shop] unknown gear id '{gearId}'");
            }
        }

        public void Tick(float deltaTime)
        {
            if (_shakeRow == null) return;

            _shakeElapsed += deltaTime;
            if (_shakeElapsed >= ShopMotion.ShakeDurationSeconds)
            {
                _shakeRow.style.translate = default;
                _shakeRow = null;
                return;
            }

            int offset = ShopMotion.ShakeOffsetUiPx(_shakeElapsed);
            _shakeRow.style.translate = new StyleTranslate(new Translate(offset, 0, 0));
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

#if UNITY_EDITOR
        /// <summary>Editor-only automated-verification hook, mirroring UIRootController's
        /// DebugForce* precedent: UI Toolkit's runtime click detection gates on live Input
        /// System device state, which synthetic pointer events from editor tooling cannot
        /// satisfy. Calls the exact same handler a real row tap invokes. Compiled out of every
        /// non-editor build.</summary>
        public PurchaseResult DebugForceRowClicked(string gearId) => _vm != null ? _vm.TryPurchase(gearId) : PurchaseResult.UnknownGear;
#endif
    }
}
