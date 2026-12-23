using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>SPEC-events.md §2.2 mirror. SkipChoiceIndex is already resolved
    /// (-1 -> Choices.Count-1) by EventSO.ToCore() — Core never sees the -1 sentinel.
    /// AvatarTint/AvatarIcon deliberately do NOT live here: they are UnityEngine types
    /// (Color/Sprite) and Game.Core has noEngineReferences. Presentation resolves them
    /// from the EventSO by id, mirroring UIRootController.ResolveTopicVisuals exactly
    /// (logged deviation from the spec's shorthand "EventDef.AvatarTint" — see report).</summary>
    public sealed class EventDef
    {
        public readonly string Id;
        public readonly EventKind Kind;
        public readonly float Weight;
        public readonly EventTriggerMask Triggers;
        public readonly int MinFollowers;
        public readonly int MaxFollowers; // 0 == unbounded
        public readonly string FromName;
        public readonly string BodyText;
        public readonly IReadOnlyList<EventChoiceDef> Choices;

        /// <summary>Already resolved (never -1 here) — the scrim/skip tap resolves this index.</summary>
        public readonly int SkipChoiceIndex;

        public EventDef(
            string id,
            EventKind kind,
            float weight,
            EventTriggerMask triggers,
            int minFollowers,
            int maxFollowers,
            string fromName,
            string bodyText,
            IReadOnlyList<EventChoiceDef> choices,
            int skipChoiceIndex)
        {
            Id = id;
            Kind = kind;
            Weight = weight;
            Triggers = triggers;
            MinFollowers = minFollowers;
            MaxFollowers = maxFollowers;
            FromName = fromName;
            BodyText = bodyText;
            Choices = choices;
            SkipChoiceIndex = skipChoiceIndex;
        }
    }
}
