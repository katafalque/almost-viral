using UnityEngine;

namespace Game.Presentation.ViewModels
{
    /// <summary>One tile in the Concept screen's 12-topic grid (SPEC-content-creation.md
    /// §10, SPEC-content-mastery.md §8). Tier/FreshnessLabel mirror TopicOptionVM's
    /// existing conventions (Fresh 9-10 / Warm 5-8 / Overdone 1-4) so the two screens
    /// read consistently.</summary>
    public sealed class ConceptTopicVM
    {
        public string TopicId { get; }
        public string DisplayName { get; }
        public Sprite Icon { get; }
        public Color AccentColor { get; }

        /// <summary>0-3 (Newbie/Familiar/Skilled/Expert). 0 when Facade.Mastery is null.</summary>
        public int Tier { get; }

        /// <summary>icon_mastery_tier{Tier}.png, resolved by UIRootController from its
        /// serialized badge array (never loaded by path at runtime -- Game.Presentation
        /// has no UnityEditor reference in a build). Null when Tier == 0 and no badge
        /// sprite is wired.</summary>
        public Sprite Badge { get; }

        public int PredictedFreshness { get; }
        public string FreshnessLabel { get; }
        public bool IsTrending { get; }

        public ConceptTopicVM(string topicId, string displayName, Sprite icon, Color accentColor, int tier, Sprite badge, int predictedFreshness, bool isTrending)
        {
            TopicId = topicId;
            DisplayName = displayName;
            Icon = icon;
            AccentColor = accentColor;
            Tier = tier;
            Badge = badge;
            PredictedFreshness = predictedFreshness;
            FreshnessLabel = predictedFreshness >= 9 ? "Fresh" : predictedFreshness >= 5 ? "Warm" : "Overdone";
            IsTrending = isTrending;
        }
    }
}
