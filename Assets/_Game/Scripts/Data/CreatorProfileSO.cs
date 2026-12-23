using Game.Core;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Influence/Creator Profile", fileName = "CreatorProfile")]
    public sealed class CreatorProfileSO : ScriptableObject
    {
        [SerializeField] private int _startingFollowers = 100;
        [SerializeField] private float _creativityBaseline = 6.0f;
        [SerializeField] private float _visualsBaseline = 5.6f;
        [SerializeField] private float _scoreVariance = 4.0f;

        public int StartingFollowers => _startingFollowers;
        public float CreativityBaseline => _creativityBaseline;
        public float VisualsBaseline => _visualsBaseline;
        public float ScoreVariance => _scoreVariance;

        public CreatorProfile ToCore()
        {
            return new CreatorProfile
            {
                StartingFollowers = _startingFollowers,
                CreativityBaseline = _creativityBaseline,
                VisualsBaseline = _visualsBaseline,
                ScoreVariance = _scoreVariance,
            };
        }
    }
}
