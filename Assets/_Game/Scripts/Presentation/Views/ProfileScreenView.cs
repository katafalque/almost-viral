using System;
using Game.Presentation.Util;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// SPEC-ui-layout-v2.md §9: Profile tab v1 — stats + a placeholder milestone grid,
    /// built once per tab entry (the ShopScreenView row-building precedent). No live
    /// subscriptions: the VM is a plain snapshot, re-bound on every visit.
    ///
    /// SPEC-content-identity.md §6 / SPEC-content-mastery.md §8 (Phase 4 dispatch 2):
    /// gained the handle row (edit button -&gt; EditHandleRequested, cooldown-gated
    /// ShopMotion shake when Identity.CanRename is false) and the specialization/
    /// mastery-list/Pivot-Announcement block (PivotClicked).
    /// </summary>
    public sealed class ProfileScreenView
    {
        private readonly VisualElement _root;
        private readonly Label _title;
        private readonly Label _valueFollowers;
        private readonly Label _valueLikes;
        private readonly Label _valuePosts;
        private readonly Label _valueLive;
        private readonly VisualElement _milestoneGrid;

        private readonly Label _handleLabel;
        private readonly Button _handleEditButton;
        private readonly Label _cooldownCaption;

        private readonly VisualElement _specializationBlock;
        private readonly VisualElement _specializationBadge;
        private readonly Label _specializationHeadline;

        private readonly VisualElement _masteryList;

        private readonly Button _pivotButton;
        private readonly Label _pivotLabel;
        private readonly Label _pivotCaption;

        private float _shakeElapsed = -1f;
        private bool CanRenameCached => _lastVm?.CanRename ?? true;
        private ProfileViewModel _lastVm;

        public event Action EditHandleRequested;
        public event Action PivotClicked;

        public ProfileScreenView(VisualElement root)
        {
            _root = root;
            _title = root.Q<Label>("profile-title");
            _valueFollowers = root.Q<Label>("stat-followers-value");
            _valueLikes = root.Q<Label>("stat-likes-value");
            _valuePosts = root.Q<Label>("stat-posts-value");
            _valueLive = root.Q<Label>("stat-live-value");
            _milestoneGrid = root.Q<VisualElement>("milestone-grid");

            _handleLabel = root.Q<Label>("profile-handle-label");
            _handleEditButton = root.Q<Button>("handle-edit-button");
            _cooldownCaption = root.Q<Label>("profile-cooldown-caption");

            _specializationBlock = root.Q<VisualElement>("specialization-block");
            _specializationBadge = root.Q<VisualElement>("specialization-badge");
            _specializationHeadline = root.Q<Label>("specialization-headline");

            _masteryList = root.Q<VisualElement>("mastery-list");

            _pivotButton = root.Q<Button>("pivot-button");
            _pivotLabel = root.Q<Label>("pivot-label");
            _pivotCaption = root.Q<Label>("pivot-caption");

            _handleEditButton.clicked += OnHandleEditClicked;
            _pivotButton.clicked += () => PivotClicked?.Invoke();
        }

        public void Bind(ProfileViewModel vm)
        {
            _lastVm = vm;

            _title.text = string.IsNullOrEmpty(vm.Title) ? "Aspiring creator" : vm.Title;
            _valueFollowers.text = vm.FollowersDisplay;
            _valueLikes.text = NumberFormatter.FormatCount(vm.TotalLikes);
            _valuePosts.text = vm.PostsPublished.ToString();
            _valueLive.text = vm.PostsLive.ToString();

            BindHandleRow(vm);
            BindSpecialization(vm);
            BindMasteryList(vm);
            BindPivot(vm);

            _milestoneGrid.Clear();
            foreach (ProfileMilestoneVM m in vm.Milestones)
            {
                var tile = new VisualElement();
                tile.AddToClassList("profile-screen__milestone");
                tile.EnableInClassList("profile-screen__milestone--locked", !m.Claimed);
                tile.pickingMode = PickingMode.Ignore; // v1: icon-only placeholder, no tap handling
                if (m.Icon != null) tile.style.backgroundImage = new StyleBackground(m.Icon);
                _milestoneGrid.Add(tile);
            }
        }

        private void BindHandleRow(ProfileViewModel vm)
        {
            _handleLabel.text = Game.Core.Identity.UsernameRules.Display(vm.Handle);

            _handleEditButton.EnableInClassList("profile-screen__handle-edit--disabled", !vm.CanRename);

            if (vm.CanRename)
            {
                _cooldownCaption.style.display = DisplayStyle.None;
            }
            else
            {
                _cooldownCaption.text = Game.Core.Identity.UsernameCopy.For(
                    Game.Core.Identity.UsernameRejection.CooldownActive, vm.DaysUntilRename);
                _cooldownCaption.style.display = DisplayStyle.Flex;
            }
        }

        private void BindSpecialization(ProfileViewModel vm)
        {
            bool hasSpec = !string.IsNullOrEmpty(vm.SpecializationTopicId);
            _specializationBlock.style.display = hasSpec ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasSpec) return;

            _specializationHeadline.text = $"{vm.SpecializationDisplayName.ToUpperInvariant()} · {vm.SpecializationTierName.ToUpperInvariant()}";
            _specializationBadge.style.backgroundImage = vm.SpecializationBadge != null
                ? new StyleBackground(vm.SpecializationBadge)
                : (StyleBackground)StyleKeyword.Null;
        }

        private void BindMasteryList(ProfileViewModel vm)
        {
            _masteryList.Clear();
            foreach (ProfileMasteryRowVM row in vm.MasteryRows)
            {
                var rowEl = new VisualElement();
                rowEl.AddToClassList("profile-screen__mastery-row");
                rowEl.pickingMode = PickingMode.Ignore;

                var icon = new VisualElement();
                icon.AddToClassList("profile-screen__mastery-row__icon");
                icon.pickingMode = PickingMode.Ignore;
                if (row.Icon != null) icon.style.backgroundImage = new StyleBackground(row.Icon);
                rowEl.Add(icon);

                var name = new Label(row.DisplayName);
                name.AddToClassList("profile-screen__mastery-row__name");
                name.pickingMode = PickingMode.Ignore;
                rowEl.Add(name);

                var pips = new VisualElement();
                pips.AddToClassList("profile-screen__mastery-row__pips");
                pips.pickingMode = PickingMode.Ignore;
                for (int p = 0; p < 3; p++)
                {
                    var pip = new VisualElement();
                    pip.AddToClassList("profile-screen__mastery-row__pip");
                    pip.EnableInClassList("profile-screen__mastery-row__pip--filled", p < row.Tier);
                    pip.pickingMode = PickingMode.Ignore;
                    pips.Add(pip);
                }
                rowEl.Add(pips);

                var xp = new Label(row.XpToNextTier > 0 ? $"{row.XpToNextTier} XP to next" : row.TierName);
                xp.AddToClassList("profile-screen__mastery-row__xp");
                xp.pickingMode = PickingMode.Ignore;
                rowEl.Add(xp);

                _masteryList.Add(rowEl);
            }
        }

        private void BindPivot(ProfileViewModel vm)
        {
            if (!vm.HasMasteryData)
            {
                _pivotButton.parent.style.display = DisplayStyle.None;
                return;
            }
            _pivotButton.parent.style.display = DisplayStyle.Flex;

            if (vm.IsPivotGraceActive)
            {
                _pivotLabel.text = $"PIVOTING · {vm.PivotGraceDaysRemaining} DAYS LEFT";
                _pivotButton.SetEnabled(false);
                _pivotButton.EnableInClassList("profile-screen__pivot-button--disabled", false);
                _pivotCaption.text = "Audience churn softened while you settle in";
            }
            else if (vm.CanAnnouncePivot)
            {
                _pivotLabel.text = "ANNOUNCE A PIVOT";
                _pivotButton.SetEnabled(true);
                _pivotButton.EnableInClassList("profile-screen__pivot-button--disabled", false);
                _pivotCaption.text = "";
            }
            else
            {
                _pivotLabel.text = "ANNOUNCE A PIVOT";
                _pivotButton.SetEnabled(false);
                _pivotButton.EnableInClassList("profile-screen__pivot-button--disabled", true);
                _pivotCaption.text = vm.DaysUntilPivotAvailable > 0
                    ? $"Available again in {vm.DaysUntilPivotAvailable} day(s)"
                    : "Reach Expert specialization to unlock";
            }
        }

        private void OnHandleEditClicked()
        {
            if (!CanRenameCached)
            {
                _shakeElapsed = 0f;
                return;
            }
            EditHandleRequested?.Invoke();
        }

        /// <summary>No live subscriptions to release — the VM is a plain per-visit
        /// snapshot (ShopViewModel-style Dispose is not needed here).</summary>
        public void Unbind()
        {
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Tick(float deltaTime)
        {
            if (_shakeElapsed < 0f) return;

            _shakeElapsed += deltaTime;
            if (_shakeElapsed >= ShopMotion.ShakeDurationSeconds)
            {
                _shakeElapsed = -1f;
                _handleEditButton.style.translate = default;
                return;
            }

            int offset = ShopMotion.ShakeOffsetUiPx(_shakeElapsed);
            _handleEditButton.style.translate = new StyleTranslate(new Translate(offset, 0, 0));
        }

#if UNITY_EDITOR
        public void DebugForceEditHandle() => OnHandleEditClicked();
        public void DebugForcePivot() => PivotClicked?.Invoke();
#endif
    }
}
