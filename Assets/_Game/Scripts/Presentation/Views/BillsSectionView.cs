using System;
using System.Collections.Generic;
using Game.Presentation.Util;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>PLAN-economy-pacing-v2 Phase 4 item 6: the Shop's "Bills" section --
    /// next due (amber when SPEC-economy-income.md §8's warning condition holds),
    /// arrears in red with a PAY button, and a short session-local history (fed by
    /// <see cref="BillHistoryLog"/> since Core carries no bill-history save state — see
    /// that class's header). Zero game logic here, same ShopScreenView precedent: state
    /// text/classes come from the caller (UIRootController reads Facade.Bills directly,
    /// the same way it already reads Facade.Wallet/Facade.Gear for the sibling views).</summary>
    public sealed class BillsSectionView
    {
        private readonly VisualElement _nextRow;
        private readonly Label _nextLabel;
        private readonly VisualElement _arrearsRow;
        private readonly Label _arrearsLabel;
        private readonly Button _payButton;
        private readonly Label _payLabel;
        private readonly VisualElement _historyHeader;
        private readonly VisualElement _historyContainer;

        public event Action PayClicked;

        public BillsSectionView(VisualElement root)
        {
            _nextRow = root.Q<VisualElement>("bills-next-row");
            _nextLabel = root.Q<Label>("bills-next-label");
            _arrearsRow = root.Q<VisualElement>("bills-arrears-row");
            _arrearsLabel = root.Q<Label>("bills-arrears-label");
            _payButton = root.Q<Button>("bills-pay-button");
            _payLabel = root.Q<Label>("bills-pay-label");
            _historyHeader = root.Q<VisualElement>("bills-history-header");
            _historyContainer = root.Q<VisualElement>("bills-history");

            _payButton.clicked += () => PayClicked?.Invoke();
        }

        /// <summary>Called on Shop entry and on every BillPaid/BillMissed/
        /// ConsequenceWeekChanged/BillDueSoon/DayAdvanced so the "IN N DAYS" count and
        /// the amber warning state stay live while the Shop tab is open.</summary>
        public void Refresh(long tierAmount, long arrears, int daysUntilDue, bool isWarning, long cash)
        {
            _nextLabel.text = BillCopyLibrary.NextDueLine(tierAmount, daysUntilDue);
            _nextRow.EnableInClassList("bills-row--warning", isWarning);

            bool inArrears = arrears > 0;
            _arrearsRow.EnableInClassList("bills-row--visible", inArrears);
            if (inArrears)
            {
                long amountDue = tierAmount + arrears;
                _arrearsLabel.text = $"IN ARREARS: ${NumberFormatter.FormatCount(arrears)}";
                _payLabel.text = $"PAY ${NumberFormatter.FormatCount(amountDue)}";
                _payButton.SetEnabled(cash >= amountDue);
                _payButton.style.opacity = cash >= amountDue ? 1f : 0.55f;
            }
        }

        /// <summary>Surgical fix pass, defect 2: toggles the "HISTORY" header (Theme's
        /// .section-label treatment, same as BILLS/GEAR SHOP) with the list itself so a
        /// fresh session's empty session-local log never shows an orphan header.</summary>
        public void SetHistory(IReadOnlyList<string> lines)
        {
            _historyContainer.Clear();
            foreach (string line in lines)
            {
                var row = new Label(line);
                row.AddToClassList("bills-history__row");
                row.pickingMode = PickingMode.Ignore;
                _historyContainer.Add(row);
            }

            _historyHeader?.EnableInClassList("bills-history-header--visible", lines.Count > 0);
        }

#if UNITY_EDITOR
        /// <summary>Gate-evidence hook, same DebugForce* precedent as ShopScreenView --
        /// UI Toolkit's runtime click detection gates on live Input System device
        /// state, which synthetic pointer events from editor tooling cannot satisfy.</summary>
        public void DebugForcePayClicked() => PayClicked?.Invoke();
        public Rect DebugPayButtonWorldBound => _payButton.worldBound;
#endif
    }
}
