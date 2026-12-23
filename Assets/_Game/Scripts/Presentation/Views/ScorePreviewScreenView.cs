using Game.Presentation.Util;
using Game.Presentation.ViewModels;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Sheet with 5 score bars (Creativity/Freshness/Visuals/Production/Engagement,
    /// ScoreCategory order) + header + Post CTA (SPEC-content-scores.md §7,
    /// SPEC-content-creation.md §10). Rows reveal staggered 80ms apart (juice
    /// minimum, preserved from Phase 2). Character is owned by the shared
    /// <see cref="Room.RoomDioramaView"/> — this screen shows the ambient Idle pose
    /// behind its sheet.
    ///
    /// The headline number is S (post-burnout), never the raw pip total; when
    /// burnout tax was actually applied the pre-burnout raw S renders struck-through
    /// beside it. The "OVERDONE" chip stays on the Freshness row only (threshold
    /// &lt;=4, row index 1 of 5).
    /// </summary>
    public sealed class ScorePreviewScreenView
    {
        private const int OverdoneThreshold = 4;

        private readonly VisualElement _root;
        private readonly VisualElement _topicIcon;
        private readonly Label _topicLabel;
        private readonly Label _captionLabel;
        private readonly VisualElement _rowCreativity;
        private readonly VisualElement _rowFreshness;
        private readonly VisualElement _rowVisuals;
        private readonly VisualElement _rowProduction;
        private readonly VisualElement _rowEngagement;
        private readonly VisualElement _trendChip;
        private readonly VisualElement _boostChip;
        private readonly Label _boostChipLabel;
        private readonly VisualElement _hypeChip;
        private readonly Label _hypeChipLabel;
        private readonly Label _rawHeadlineLabel;
        private readonly VisualElement _rawHeadlineStrike;
        private readonly Label _headlineLabel;
        private readonly Button _postButton;
        private readonly Label _postButtonLabel;

        public event System.Action PostClicked;

        public ScorePreviewScreenView(VisualElement root)
        {
            _root = root;
            ResponsiveAspect.Bind(_root);

            _topicIcon = root.Q<VisualElement>("topic-icon");
            _topicLabel = root.Q<Label>("topic-name");
            _captionLabel = root.Q<Label>("overall-label");
            _rowCreativity = root.Q<VisualElement>("row-creativity");
            _rowFreshness = root.Q<VisualElement>("row-freshness");
            _rowVisuals = root.Q<VisualElement>("row-visuals");
            _rowProduction = root.Q<VisualElement>("row-production");
            _rowEngagement = root.Q<VisualElement>("row-engagement");
            _trendChip = root.Q<VisualElement>("trend-chip");
            _boostChip = root.Q<VisualElement>("boost-chip");
            _boostChipLabel = root.Q<Label>("boost-chip-label");
            _hypeChip = root.Q<VisualElement>("hype-chip");
            _hypeChipLabel = root.Q<Label>("hype-chip-label");
            _rawHeadlineLabel = root.Q<Label>("raw-headline-label");
            _rawHeadlineStrike = root.Q<VisualElement>("raw-headline-strike");
            _headlineLabel = root.Q<Label>("headline-label");
            _postButton = root.Q<Button>("post-button");
            _postButtonLabel = root.Q<Label>("post-button-label");

            _postButton.clicked += () => PostClicked?.Invoke();
        }

        public void Bind(ScorePreviewViewModel vm)
        {
            if (vm.TopicIcon != null) _topicIcon.style.backgroundImage = new StyleBackground(vm.TopicIcon);
            _topicLabel.text = vm.TopicName;
            // PLAN-economy-pacing-v2 Phase 4 item 2: SPEC-economy-costs.md §9 --
            // "the Post button reads POST · −$80."
            _postButtonLabel.text = CreationStageLabels.PostButtonLabel(vm.FinalCostCash);
            _captionLabel.text = $"{vm.TopicName} - {vm.OverallLabel}";
            SetTrending(vm.IsTrending);
            SetBoost(vm.NextPostReachBonusPercent);
            SetHypeChance(vm.HypeChancePermille);

            _headlineLabel.text = $"S {vm.SEffective}";
            if (vm.IsBurnoutApplied)
            {
                _rawHeadlineLabel.text = $"{vm.SRaw}";
                _rawHeadlineLabel.style.display = DisplayStyle.Flex;
                _rawHeadlineStrike.style.display = DisplayStyle.Flex;
                _rawHeadlineStrike.schedule.Execute(() => PositionStrike(_rawHeadlineLabel, _rawHeadlineStrike));
            }
            else
            {
                _rawHeadlineLabel.style.display = DisplayStyle.None;
                _rawHeadlineStrike.style.display = DisplayStyle.None;
            }

            SetRow(_rowCreativity, vm.Scores.Creativity, isOverdoneCapable: false);
            SetRow(_rowFreshness, vm.Scores.Freshness, isOverdoneCapable: true);
            SetRow(_rowVisuals, vm.Scores.Visuals, isOverdoneCapable: false);
            SetRow(_rowProduction, vm.Scores.Production, isOverdoneCapable: false);
            SetRow(_rowEngagement, vm.Scores.Engagement, isOverdoneCapable: false);

            HideRow(_rowCreativity);
            HideRow(_rowFreshness);
            HideRow(_rowVisuals);
            HideRow(_rowProduction);
            HideRow(_rowEngagement);

            ScheduleReveal(_rowCreativity, 0);
            ScheduleReveal(_rowFreshness, 80);
            ScheduleReveal(_rowVisuals, 160);
            ScheduleReveal(_rowProduction, 240);
            ScheduleReveal(_rowEngagement, 320);
        }

        /// <summary>label and strike are siblings under the same headline-row parent
        /// (ScorePreviewScreen.uxml), so layout.x/y are already parent-relative -- no
        /// worldBound math needed.</summary>
        private static void PositionStrike(Label label, VisualElement strike)
        {
            strike.style.left = label.layout.x;
            strike.style.top = label.layout.y + label.layout.height / 2f - 3f;
            strike.style.width = label.layout.width;
        }

        /// <summary>SPEC-trends.md §5.2: called both from Bind and live from
        /// ScorePreviewFlowState's TrendChanged subscription — a lightweight toggle
        /// that never re-triggers the staggered score-row reveal.</summary>
        public void SetTrending(bool isTrending)
        {
            _trendChip.style.display = isTrending ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>SPEC-events.md §8.5: set once from Bind, no live subscription
        /// (event presentation is gated to Home — the boost cannot change here).</summary>
        private void SetBoost(int percent)
        {
            if (percent == 0)
            {
                _boostChip.style.display = DisplayStyle.None;
                return;
            }

            string sign = percent > 0 ? "+" : "";
            _boostChipLabel.text = $"NEXT POST {sign}{percent}% REACH";
            _boostChip.EnableInClassList("score-preview-screen__boost-chip--positive", percent > 0);
            _boostChip.EnableInClassList("score-preview-screen__boost-chip--negative", percent < 0);
            _boostChip.style.display = DisplayStyle.Flex;
        }

        /// <summary>SPEC-content-mastery.md §8: "HYPE CHANCE nn%" chip, permille/10.0
        /// formatted to one decimal. Hidden at 0 (no Mastery, or a hard-gated post).</summary>
        private void SetHypeChance(int hypeChancePermille)
        {
            if (hypeChancePermille <= 0)
            {
                _hypeChip.style.display = DisplayStyle.None;
                return;
            }

            _hypeChipLabel.text = $"HYPE CHANCE {hypeChancePermille / 10.0:0.#}%";
            _hypeChip.style.display = DisplayStyle.Flex;
        }

        private static void SetRow(VisualElement row, int score, bool isOverdoneCapable)
        {
            row.Q<Label>("row-value").text = $"{score}/10";
            row.Q<VisualElement>("row-fill").style.width = Length.Percent(score / 10f * 100f);

            if (isOverdoneCapable)
            {
                VisualElement chip = row.Q<VisualElement>("overdone-chip");
                chip.style.display = score <= OverdoneThreshold ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private static void HideRow(VisualElement row)
        {
            row.style.opacity = 0f;
            row.style.translate = new StyleTranslate(new Translate(0, 12, 0));
        }

        private static void ScheduleReveal(VisualElement row, long delayMs)
        {
            row.schedule.Execute(() =>
            {
                row.style.opacity = 1f;
                row.style.translate = new StyleTranslate(new Translate(0, 0, 0));
            }).StartingIn(delayMs);
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
