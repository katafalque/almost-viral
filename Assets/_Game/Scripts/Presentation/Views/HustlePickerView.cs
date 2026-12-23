using System;
using Game.Presentation.ViewModels;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>PLAN-economy-pacing-v2 Phase 4 item 3: the side-hustle picker
    /// (SPEC-economy-income.md §8). Blocking scrim+sheet overlay, same
    /// SummaryCardView/ShopScreenView precedent -- rows are built programmatically per
    /// hustle (per-item data cannot live in UXML). Zero game logic: state text/classes
    /// come straight from <see cref="HustlePickerViewModel"/>.</summary>
    public sealed class HustlePickerView
    {
        private readonly VisualElement _overlay;
        private readonly VisualElement _scrim;
        private readonly Label _ticksLabel;
        private readonly VisualElement _rowsContainer;
        private readonly Button _closeButton;

        public bool IsShowing { get; private set; }

        public event Action<string> WorkClicked;
        public event Action Dismissed;

        public HustlePickerView(VisualElement root)
        {
            _overlay = root.Q<VisualElement>("hustle-overlay");
            _scrim = root.Q<VisualElement>("hustle-scrim");
            _ticksLabel = root.Q<Label>("hustle-ticks-label");
            _rowsContainer = root.Q<VisualElement>("hustle-rows");
            _closeButton = root.Q<Button>("hustle-close-button");

            _closeButton.clicked += () => Dismissed?.Invoke();
            _scrim.RegisterCallback<ClickEvent>(_ => Dismissed?.Invoke());

            _overlay.style.display = DisplayStyle.None;
        }

        public void Show(HustlePickerViewModel vm)
        {
            Refresh(vm);
            _overlay.style.display = DisplayStyle.Flex;
            IsShowing = true;
        }

        public void Hide()
        {
            _overlay.style.display = DisplayStyle.None;
            IsShowing = false;
        }

        /// <summary>Rebuilds every row wholesale -- simplest-correct-thing, same
        /// ProductionScreenView precedent, and cheap at 3 hustles.</summary>
        public void Refresh(HustlePickerViewModel vm)
        {
            _ticksLabel.text = $"{vm.TicksRemainingToday}h left today";

            _rowsContainer.Clear();
            foreach (HustleRowVM row in vm.Rows)
            {
                _rowsContainer.Add(BuildRow(row));
            }
        }

        private VisualElement BuildRow(HustleRowVM row)
        {
            var container = new VisualElement();
            container.AddToClassList("hustle-row");
            container.AddToClassList("hairline-bottom");
            container.EnableInClassList("hustle-row--unavailable", !row.IsAvailable);

            var header = new VisualElement();
            header.AddToClassList("hustle-row__header");
            header.pickingMode = PickingMode.Ignore;

            var name = new Label(row.DisplayName);
            name.AddToClassList("hustle-row__name");
            name.pickingMode = PickingMode.Ignore;
            header.Add(name);

            var terms = new Label($"{row.HoursLabel} · {row.PayLabel}");
            terms.AddToClassList("hustle-row__terms");
            terms.pickingMode = PickingMode.Ignore;
            header.Add(terms);

            container.Add(header);

            var flavor = new Label(row.FlavorLine);
            flavor.AddToClassList("hustle-row__flavor");
            flavor.pickingMode = PickingMode.Ignore;
            container.Add(flavor);

            var actionRow = new VisualElement();
            actionRow.AddToClassList("hustle-row__action-row");
            actionRow.pickingMode = PickingMode.Ignore;

            if (row.IsAvailable)
            {
                string hustleId = row.HustleId;
                var workButton = new Button(() => WorkClicked?.Invoke(hustleId));
                workButton.AddToClassList("btn-hit");
                workButton.AddToClassList("hustle-row__work-button");
                var inner = new VisualElement();
                inner.AddToClassList("btn");
                inner.AddToClassList("btn-primary");
                inner.pickingMode = PickingMode.Ignore;
                var label = new Label("WORK");
                label.AddToClassList("btn__label");
                label.pickingMode = PickingMode.Ignore;
                inner.Add(label);
                workButton.Add(inner);
                actionRow.Add(workButton);
            }
            else
            {
                // SPEC-economy-income.md §8: unavailable hustles show WHY -- never a
                // bare grey-out.
                var reason = new Label(row.UnavailableReason);
                reason.AddToClassList("hustle-row__reason");
                reason.pickingMode = PickingMode.Ignore;
                actionRow.Add(reason);
            }

            container.Add(actionRow);
            return container;
        }

#if UNITY_EDITOR
        /// <summary>Gate-evidence hook, same DebugForce* precedent as ShopScreenView.</summary>
        public void DebugForceWorkClicked(string hustleId) => WorkClicked?.Invoke(hustleId);
        public void DebugForceDismissed() => Dismissed?.Invoke();
#endif
    }
}
