namespace Game.Core
{
    /// <summary>Pure mirror of EventConfigSO. See SPEC-events.md §7.</summary>
    public sealed class EventConfig
    {
        public double PublishTriggerChance;
        public double DayTriggerChance;
        public int MinTicksBetweenEvents;
        public int EventHistoryLength;

        public static EventConfig Default()
        {
            return new EventConfig
            {
                PublishTriggerChance = 0.45,
                DayTriggerChance = 0.12,
                MinTicksBetweenEvents = 24,
                EventHistoryLength = 6,
            };
        }
    }
}
