using System;
using System.Collections.Generic;
using Game.Presentation.ViewModels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Stage 1 of the 3-stage creation flow (SPEC-content-creation.md §10,
    /// SPEC-content-mastery.md §8): 12-topic grid (icon + name + 0-3 mastery tier pips
    /// + TRENDING chip), a 5-chip format row, a live affinity readout (SHINES/-/
    /// CLASHES), the Freshness prediction, and the commit button showing the stage's
    /// tick cost. Reuses TopicSelectScreenView's row-click ClickEvent pattern (real
    /// synthetic Down+Up clicks work on the tiles) -- only the commit/cancel buttons
    /// need the editor DebugForce* precedent (Button.clickable gates on live Input
    /// System device state).
    /// </summary>
    public sealed class ConceptScreenView
    {
        private readonly VisualElement _root;
        private readonly VisualElement _scrim;
        private readonly VisualElement _gridContainer;
        private readonly VisualElement _formatRowContainer;
        private readonly Label _affinityLabel;
        private readonly Label _freshnessLabel;
        private readonly VisualElement _reachChip;
        private readonly Label _reachChipLabel;
        private readonly Button _cancelButton;
        private readonly Button _commitButton;
        private readonly Label _commitLabel;
        private readonly Label _costChipLabel;

        private readonly Dictionary<string, VisualElement> _tilesByTopicId = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, VisualElement> _chipsByFormatId = new Dictionary<string, VisualElement>();

        public event Action<string> TopicPicked;
        public event Action<string> FormatPicked;
        public event Action CommitClicked;
        public event Action BackClicked;

        public ConceptScreenView(VisualElement root)
        {
            _root = root;
            _scrim = root.Q<VisualElement>("concept-scrim");
            _gridContainer = root.Q<VisualElement>("concept-grid");
            _formatRowContainer = root.Q<VisualElement>("concept-format-row");
            _affinityLabel = root.Q<Label>("affinity-label");
            _freshnessLabel = root.Q<Label>("freshness-label");
            _reachChip = root.Q<VisualElement>("reach-chip");
            _reachChipLabel = root.Q<Label>("reach-chip-label");
            _cancelButton = root.Q<Button>("cancel-button");
            _commitButton = root.Q<Button>("commit-button");
            _commitLabel = root.Q<Label>("commit-label");
            _costChipLabel = root.Q<Label>("stage-cost-label");

            _cancelButton.clicked += () => BackClicked?.Invoke();
            _scrim.RegisterCallback<ClickEvent>(_ => BackClicked?.Invoke());
            _commitButton.clicked += () => CommitClicked?.Invoke();
        }

        /// <summary>SPEC-content-mastery.md §5 (plan 4.4): specializationTier gates the
        /// off-spec warning glyph — only an Expert (tier 3) audience has the
        /// expectations that could churn, and only for topics they haven't grown into
        /// (TierFor(topic) &lt; 3) that aren't the specialization itself. Gentle by
        /// design (Spec E: "challenge, not punishment") — a small corner glyph, not a
        /// blocking dialog, reusing the existing accent-tinted dot treatment rather
        /// than a new alarm icon.</summary>
        public void Bind(ConceptViewModel vm, string specializationTopicId, int specializationTier)
        {
            _gridContainer.Clear();
            _tilesByTopicId.Clear();

            foreach (ConceptTopicVM topic in vm.Topics)
            {
                var tile = new VisualElement();
                tile.AddToClassList("concept-tile");
                bool isSpecialization = !string.IsNullOrEmpty(specializationTopicId) && specializationTopicId == topic.TopicId;
                tile.EnableInClassList("concept-tile--specialization", isSpecialization);

                bool offSpecWarning = specializationTier >= 3 && !isSpecialization && topic.Tier < 3;
                if (offSpecWarning)
                {
                    var warning = new VisualElement();
                    warning.AddToClassList("concept-tile__warning");
                    warning.pickingMode = PickingMode.Ignore;
                    var warningGlyph = new Label("!");
                    warningGlyph.AddToClassList("concept-tile__warning-glyph");
                    warningGlyph.pickingMode = PickingMode.Ignore;
                    warning.Add(warningGlyph);
                    tile.Add(warning);
                }

                var icon = new VisualElement();
                icon.AddToClassList("concept-tile__icon");
                icon.pickingMode = PickingMode.Ignore;
                if (topic.Icon != null) icon.style.backgroundImage = new StyleBackground(topic.Icon);
                tile.Add(icon);

                var name = new Label(topic.DisplayName);
                name.AddToClassList("concept-tile__name");
                name.pickingMode = PickingMode.Ignore;
                tile.Add(name);

                var metaRow = new VisualElement();
                metaRow.AddToClassList("concept-tile__meta-row");
                metaRow.pickingMode = PickingMode.Ignore;

                if (topic.Tier > 0 && topic.Badge != null)
                {
                    var badge = new VisualElement();
                    badge.AddToClassList("concept-tile__badge");
                    badge.pickingMode = PickingMode.Ignore;
                    badge.style.backgroundImage = new StyleBackground(topic.Badge);
                    metaRow.Add(badge);
                }

                for (int p = 0; p < 3; p++)
                {
                    var pip = new VisualElement();
                    pip.AddToClassList("concept-pip");
                    pip.EnableInClassList("concept-pip--filled", p < topic.Tier);
                    pip.pickingMode = PickingMode.Ignore;
                    metaRow.Add(pip);
                }
                tile.Add(metaRow);

                if (topic.IsTrending)
                {
                    var chip = new VisualElement();
                    chip.AddToClassList("chip-muted");
                    chip.AddToClassList("chip-trend");
                    chip.AddToClassList("concept-tile__trend-chip");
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

                    tile.Add(chip);
                }

                string topicId = topic.TopicId;
                tile.RegisterCallback<ClickEvent>(_ => TopicPicked?.Invoke(topicId));

                _tilesByTopicId[topicId] = tile;
                _gridContainer.Add(tile);
            }

            _formatRowContainer.Clear();
            _chipsByFormatId.Clear();

            foreach (ConceptFormatVM format in vm.Formats)
            {
                var chip = new VisualElement();
                chip.AddToClassList("concept-format-chip");
                // SPEC-economy-costs.md §9: dimmed, price still legible -- NEVER hidden.
                // The tap itself stays live (TrySetConcept accepts any format id; the
                // real gate is CurrentCost vs cash at Production's budget-tier step).
                chip.EnableInClassList("concept-format-chip--unaffordable", !format.IsAffordable);

                var icon = new VisualElement();
                icon.AddToClassList("concept-format-chip__icon");
                icon.pickingMode = PickingMode.Ignore;
                if (format.Icon != null) icon.style.backgroundImage = new StyleBackground(format.Icon);
                chip.Add(icon);

                var name = new Label(format.DisplayName);
                name.AddToClassList("concept-format-chip__name");
                name.pickingMode = PickingMode.Ignore;
                chip.Add(name);

                var price = new Label(format.BaseCostCash <= 0 ? "FREE" : "$" + format.BaseCostCash);
                price.AddToClassList("concept-format-chip__price");
                price.pickingMode = PickingMode.Ignore;
                chip.Add(price);

                string formatId = format.FormatId;
                chip.RegisterCallback<ClickEvent>(_ => FormatPicked?.Invoke(formatId));

                _chipsByFormatId[formatId] = chip;
                _formatRowContainer.Add(chip);
            }
        }

        public void SetSelectedTopic(string topicId)
        {
            foreach (KeyValuePair<string, VisualElement> kv in _tilesByTopicId)
            {
                kv.Value.EnableInClassList("concept-tile--selected", kv.Key == topicId);
            }
        }

        public void SetSelectedFormat(string formatId)
        {
            foreach (KeyValuePair<string, VisualElement> kv in _chipsByFormatId)
            {
                kv.Value.EnableInClassList("concept-format-chip--selected", kv.Key == formatId);
            }
        }

        public void SetAffinityReadout(string text)
        {
            _affinityLabel.text = text;
        }

        public void SetFreshnessPrediction(int freshness, string label)
        {
            _freshnessLabel.text = $"Freshness: {label} ({freshness}/10)";
        }

        public void SetReachBonus(int percent)
        {
            _reachChip.EnableInClassList("shell-chip--reach", percent != 0);
            _reachChipLabel.text = ShellChipText.ChipLabel(percent);
        }

        public void SetCommitLabel(string text)
        {
            _commitLabel.text = text;
        }

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2: the running-cost chip
        /// ("— $X" / "— FREE"), visible from Concept onward.</summary>
        public void SetCostChip(string text)
        {
            _costChipLabel.text = text;
        }

        public void SetCommitEnabled(bool enabled)
        {
            _commitButton.SetEnabled(enabled);
            _commitButton.style.opacity = enabled ? 1f : 0.55f;
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

#if UNITY_EDITOR
        public void DebugForceCommit() => CommitClicked?.Invoke();
        public void DebugForceBack() => BackClicked?.Invoke();
#endif
    }
}
