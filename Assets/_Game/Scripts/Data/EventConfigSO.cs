using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Mirrors EventConfig. See SPEC-events.md §7.</summary>
    [CreateAssetMenu(menuName = "Influence/Event Config", fileName = "EventConfig")]
    public sealed class EventConfigSO : ScriptableObject
    {
        [SerializeField] private double _publishTriggerChance = 0.45;
        [SerializeField] private double _dayTriggerChance = 0.12;
        [SerializeField, Min(0)] private int _minTicksBetweenEvents = 24;
        [SerializeField, Min(1)] private int _eventHistoryLength = 6;

        public double PublishTriggerChance => _publishTriggerChance;
        public double DayTriggerChance => _dayTriggerChance;
        public int MinTicksBetweenEvents => _minTicksBetweenEvents;
        public int EventHistoryLength => _eventHistoryLength;

        public EventConfig ToCore()
        {
            return new EventConfig
            {
                PublishTriggerChance = _publishTriggerChance,
                DayTriggerChance = _dayTriggerChance,
                MinTicksBetweenEvents = _minTicksBetweenEvents,
                EventHistoryLength = _eventHistoryLength,
            };
        }
    }
}
