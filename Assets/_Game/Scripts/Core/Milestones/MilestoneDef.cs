namespace Game.Core
{
    /// <summary>SPEC-milestones.md §4.1. Pure data — no UnityEngine reference
    /// (Game.Core has noEngineReferences). Presentation resolves visuals by Id via
    /// ResolveMilestoneVisuals, exactly like ResolveEventVisuals/ResolveTopicVisuals.</summary>
    public sealed class MilestoneDef
    {
        public readonly string Id;
        public readonly int FollowerThreshold;
        public readonly string Title;
        public readonly string CardHeadline;
        public readonly string FlavorText;
        public readonly long CashBonus;

        public MilestoneDef(string id, int followerThreshold, string title, string cardHeadline, string flavorText, long cashBonus)
        {
            Id = id;
            FollowerThreshold = followerThreshold;
            Title = title;
            CardHeadline = cardHeadline;
            FlavorText = flavorText;
            CashBonus = cashBonus;
        }
    }
}
