using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>SPEC-events.md §2.2: ONE schema covers all four archetypes (Comment/
    /// Collab/Viral/Hater) — Kind is COSMETIC ONLY, the mechanic is Choices.Count.</summary>
    [CreateAssetMenu(menuName = "Influence/Event", fileName = "Event")]
    public sealed class EventSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private EventKind _kind = EventKind.Comment;
        [SerializeField, Min(0.0001f)] private float _weight = 1f;
        [SerializeField] private EventTriggerMask _triggers = EventTriggerMask.Any;

        [SerializeField, Min(0)] private int _minFollowers = 0;
        [SerializeField, Min(0)] private int _maxFollowers = 0; // 0 == unbounded

        [SerializeField] private string _fromName;
        [SerializeField, TextArea] private string _bodyText;
        [SerializeField] private Color _avatarTint = new Color(0.639f, 0.447f, 0.302f); // --color-avatar #A3724D
        [SerializeField] private Sprite _avatarIcon;

        [SerializeField] private List<EventChoiceEntry> _choices = new List<EventChoiceEntry>();

        [Tooltip("-1 = last choice. The skip/scrim tap resolves THIS choice — it must be the passive option.")]
        [SerializeField] private int _skipChoiceIndex = -1;

        public string Id => _id;
        public EventKind Kind => _kind;
        public float Weight => _weight;
        public EventTriggerMask Triggers => _triggers;
        public int MinFollowers => _minFollowers;
        public int MaxFollowers => _maxFollowers;
        public string FromName => _fromName;
        public string BodyText => _bodyText;
        public Color AvatarTint => _avatarTint;
        public Sprite AvatarIcon => _avatarIcon;
        public IReadOnlyList<EventChoiceEntry> Choices => _choices;
        public int SkipChoiceIndex => _skipChoiceIndex;

        public int ResolvedSkipChoiceIndex => _skipChoiceIndex == -1 ? _choices.Count - 1 : _skipChoiceIndex;

        public EventDef ToCore()
        {
            var choices = new List<EventChoiceDef>(_choices.Count);
            foreach (EventChoiceEntry c in _choices)
            {
                choices.Add(new EventChoiceDef(c.Label, c.ResultText,
                    new EventEffects(c.FollowersDelta, c.NextPostReachBonusPercent)));
            }

            return new EventDef(_id, _kind, _weight, _triggers, _minFollowers, _maxFollowers,
                _fromName, _bodyText, choices, ResolvedSkipChoiceIndex);
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogError($"EventSO '{name}': _id must not be empty.", this);
            }

            int count = _choices?.Count ?? 0;
            if (count < 1 || count > 3)
            {
                Debug.LogError($"EventSO '{name}': _choices.Count must be in [1,3] (currently {count}).", this);
            }

            if (_choices != null)
            {
                foreach (EventChoiceEntry c in _choices)
                {
                    if (string.IsNullOrEmpty(c.Label))
                    {
                        Debug.LogError($"EventSO '{name}': a choice has an empty _label.", this);
                    }
                    else if (c.Label.Length > 28)
                    {
                        Debug.LogError($"EventSO '{name}': choice label '{c.Label}' exceeds 28 chars.", this);
                    }

                    if (!string.IsNullOrEmpty(c.ResultText) && c.ResultText.Length > 60)
                    {
                        Debug.LogError($"EventSO '{name}': choice resultText exceeds 60 chars.", this);
                    }
                }
            }

            if (_weight <= 0f)
            {
                Debug.LogError($"EventSO '{name}': _weight must be > 0.", this);
            }

            if (_skipChoiceIndex != -1 && (_skipChoiceIndex < 0 || _skipChoiceIndex >= count))
            {
                Debug.LogError($"EventSO '{name}': _skipChoiceIndex must be -1 or in [0, Count-1].", this);
            }

            if (_triggers == EventTriggerMask.None)
            {
                Debug.LogError($"EventSO '{name}': _triggers must not be None.", this);
            }

            if (_maxFollowers != 0 && _maxFollowers <= _minFollowers)
            {
                Debug.LogError($"EventSO '{name}': _maxFollowers must be 0 or > _minFollowers.", this);
            }

            if (!string.IsNullOrEmpty(_fromName) && _fromName.Length > 18)
            {
                Debug.LogError($"EventSO '{name}': _fromName exceeds 18 chars.", this);
            }

            if (!string.IsNullOrEmpty(_bodyText) && _bodyText.Length > 120)
            {
                Debug.LogError($"EventSO '{name}': _bodyText exceeds 120 chars.", this);
            }
        }
    }
}
