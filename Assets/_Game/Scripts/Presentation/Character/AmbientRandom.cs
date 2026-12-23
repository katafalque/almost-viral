using Game.Core;

namespace Game.Presentation.Character
{
    /// <summary>Wraps <see cref="DeterministicRng"/> (SplitMix64) for ambient presentation
    /// randomness — never UnityEngine.Random (project determinism convention).</summary>
    public sealed class AmbientRandom : IAmbientRandom
    {
        private DeterministicRng _rng;

        public AmbientRandom(ulong seed)
        {
            _rng = new DeterministicRng(seed);
        }

        public float NextFloat()
        {
            return (float)_rng.NextDouble();
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0) return 0;
            int value = (int)(_rng.NextDouble() * maxExclusive);
            return value >= maxExclusive ? maxExclusive - 1 : value;
        }
    }
}
