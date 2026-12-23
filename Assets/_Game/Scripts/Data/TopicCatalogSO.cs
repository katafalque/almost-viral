using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// The only place the game learns which topics exist. Adding topic #4 = create
    /// the SO + drag it into this list. Zero code changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Topic Catalog", fileName = "TopicCatalog")]
    public sealed class TopicCatalogSO : ScriptableObject
    {
        [SerializeField] private List<TopicSO> _topics = new List<TopicSO>();

        public IReadOnlyList<TopicSO> Topics => _topics;
    }
}
