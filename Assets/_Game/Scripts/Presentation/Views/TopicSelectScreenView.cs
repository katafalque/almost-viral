using System;
using Game.Presentation.ViewModels;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Topic-picker modal (scrim + bottom sheet, Phase 2 §1). Rows reuse the
    /// PostCardView.uss ".post-row"/".thumb" classes with a chevron affordance
    /// swapped in for the heart/likes stat block. Data-flag: row captions
    /// ("Fast trends, high energy") are dropped — TopicOptionVM has no caption
    /// field and adding one would be a view-model change (out of scope for a
    /// skin pass); rows vertically center the title alone per the flag's own
    /// documented fallback. The chevron glyph is a plain USS background-image
    /// (TopicSelectScreen.uss ".topic-row__chevron"), not a runtime asset load,
    /// so this stays build-safe (no AssetDatabase/editor-only calls).
    /// Room + character are owned by the shared <see cref="Room.RoomDioramaView"/>
    /// (SPEC-pixel-pivot-phase4 §2/§9), which shows through the scrim on this modal.
    /// </summary>
    public sealed class TopicSelectScreenView
    {
        private readonly VisualElement _root;
        private readonly VisualElement _scrim;
        private readonly VisualElement _rowsContainer;
        private readonly Button _cancelButton;
        private readonly VisualElement _reachChip;
        private readonly Label _reachChipLabel;

        public event Action<string> TopicPicked;
        public event Action BackClicked;

        public TopicSelectScreenView(VisualElement root)
        {
            _root = root;
            _rowsContainer = root.Q<VisualElement>("topic-rows");
            _cancelButton = root.Q<Button>("cancel-button");
            _scrim = root.Q<VisualElement>("scrim");
            _reachChip = root.Q<VisualElement>("reach-chip");
            _reachChipLabel = root.Q<Label>("reach-chip-label");

            _cancelButton.clicked += () => BackClicked?.Invoke();
            _scrim.RegisterCallback<ClickEvent>(_ => BackClicked?.Invoke());
        }

        /// <summary>SPEC-ui-layout-v2.md §9: mirrors the shell's own reach-chip slot
        /// (R1 — "and appears inside the Create flow at topic selection where the
        /// decision actually happens"). Hidden for 0 (chip's own base class already
        /// defaults to display:none).</summary>
        public void SetReachBonus(int percent)
        {
            _reachChip.EnableInClassList("shell-chip--reach", percent != 0);
            _reachChipLabel.text = ShellChipText.ChipLabel(percent);
        }

        public void Bind(TopicSelectViewModel vm)
        {
            _rowsContainer.Clear();

            foreach (TopicOptionVM option in vm.Options)
            {
                var row = new VisualElement();
                row.AddToClassList("post-row");
                row.AddToClassList("row-pressable");
                row.AddToClassList("hairline-bottom");

                var thumb = new VisualElement();
                thumb.AddToClassList("thumb");
                thumb.AddToClassList("post-row__thumb");

                var icon = new VisualElement();
                icon.AddToClassList("thumb__icon");
                icon.pickingMode = PickingMode.Ignore;
                if (option.Icon != null) icon.style.backgroundImage = new StyleBackground(option.Icon);
                thumb.Add(icon);

                var body = new VisualElement();
                body.AddToClassList("post-row__body");
                body.pickingMode = PickingMode.Ignore;

                var name = new Label(option.DisplayName);
                name.AddToClassList("post-row__title");
                name.pickingMode = PickingMode.Ignore;
                body.Add(name);

                if (option.IsTrending)
                {
                    // SPEC-trends.md §5.1: TRENDING chip, reuses the shared .chip-trend
                    // (tinted ui_chip_overdone.png) — every non-interactive child of this
                    // pressable row must be Ignore (S2.4b lesson).
                    var chip = new VisualElement();
                    chip.AddToClassList("chip-muted");
                    chip.AddToClassList("chip-trend");
                    chip.pickingMode = PickingMode.Ignore;

                    var flame = new VisualElement();
                    flame.AddToClassList("icon-16");
                    flame.AddToClassList("chip-trend__flame");
                    flame.pickingMode = PickingMode.Ignore;
                    chip.Add(flame);

                    var trendLabel = new Label("TRENDING");
                    trendLabel.AddToClassList("chip-muted__label");
                    trendLabel.pickingMode = PickingMode.Ignore;
                    chip.Add(trendLabel);

                    body.Add(chip);
                }

                var chevron = new VisualElement();
                chevron.AddToClassList("icon-16");
                chevron.AddToClassList("topic-row__chevron");
                chevron.pickingMode = PickingMode.Ignore;

                row.Add(thumb);
                row.Add(body);
                row.Add(chevron);

                string topicId = option.TopicId;
                row.RegisterCallback<ClickEvent>(_ => TopicPicked?.Invoke(topicId));

                _rowsContainer.Add(row);
            }
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
