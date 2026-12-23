using UnityEngine;

namespace Game.Presentation.ViewModels
{
    /// <summary>One topic card on TopicSelectScreen. FreshnessLabel per SPEC §6.3:
    /// Fresh 9-10 / Warm 5-8 / Overdone 1-4.</summary>
    public sealed class TopicOptionVM
    {
        public string TopicId { get; }
        public string DisplayName { get; }
        public Sprite Icon { get; }
        public Color AccentColor { get; }
        public int PredictedFreshness { get; }
        public string FreshnessLabel { get; }

        /// <summary>SPEC-trends.md §5.1: true when this topic is the current trend.
        /// Trailing optional ctor param so existing call sites compile unchanged.</summary>
        public bool IsTrending { get; }

        public TopicOptionVM(string topicId, string displayName, Sprite icon, Color accentColor, int predictedFreshness, bool isTrending = false)
        {
            TopicId = topicId;
            DisplayName = displayName;
            Icon = icon;
            AccentColor = accentColor;
            PredictedFreshness = predictedFreshness;
            FreshnessLabel = predictedFreshness >= 9 ? "Fresh" : predictedFreshness >= 5 ? "Warm" : "Overdone";
            IsTrending = isTrending;
        }
    }
}
