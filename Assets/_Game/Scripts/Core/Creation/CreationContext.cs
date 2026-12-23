namespace Game.Core.Creation
{
    /// <summary>SPEC-content-creation.md §6. Everything CreationScoring.Evaluate needs
    /// beyond the plan/jitter/chosen-card -- resolved once, at Concept commit (topic/
    /// format/mastery tier) and at session construction (postIndex/seed).</summary>
    public readonly struct CreationContext
    {
        public readonly TopicDef Topic;
        public readonly FormatDef Format;
        public readonly int MasteryTier;
        public readonly EffortModifiers Gear;
        public readonly int PostIndex;
        public readonly int Seed;

        public CreationContext(TopicDef topic, FormatDef format, int masteryTier, EffortModifiers gear, int postIndex, int seed)
        {
            Topic = topic;
            Format = format;
            MasteryTier = masteryTier;
            Gear = gear;
            PostIndex = postIndex;
            Seed = seed;
        }
    }
}
