using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Influence/Topic", fileName = "Topic")]
    public sealed class TopicSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Sprite _icon;
        [SerializeField] private Color _accentColor = Color.white;
        [SerializeField] private float _audienceScale = 1.00f;
        [SerializeField] private float _freshnessResistance = 1.00f;
        [SerializeField, TextArea] private string _flavorText;

        /// <summary>SPEC-content-creation.md §4.2: 1-2 format ids this topic shines in.
        /// No id may appear in both this and _weakFormatIds (validated).</summary>
        [SerializeField] private List<string> _strongFormatIds = new List<string>();

        /// <summary>1-2 format ids this topic clashes with.</summary>
        [SerializeField] private List<string> _weakFormatIds = new List<string>();

        public string Id => _id;
        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public Color AccentColor => _accentColor;
        public float AudienceScale => _audienceScale;
        public float FreshnessResistance => _freshnessResistance;
        public string FlavorText => _flavorText;
        public IReadOnlyList<string> StrongFormatIds => _strongFormatIds;
        public IReadOnlyList<string> WeakFormatIds => _weakFormatIds;

        public TopicDef ToCore()
        {
            return new TopicDef(_id, _audienceScale, _freshnessResistance, _strongFormatIds, _weakFormatIds);
        }

        private void OnValidate()
        {
            if (_strongFormatIds == null || _weakFormatIds == null) return;

            foreach (string id in _strongFormatIds)
            {
                if (!string.IsNullOrEmpty(id) && _weakFormatIds.Contains(id))
                {
                    Debug.LogError($"TopicSO '{name}': format id '{id}' is in both _strongFormatIds and _weakFormatIds.", this);
                }
            }
        }
    }
}
