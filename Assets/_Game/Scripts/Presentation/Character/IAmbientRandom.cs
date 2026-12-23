namespace Game.Presentation.Character
{
    /// <summary>Randomness seam for <see cref="AmbientStateMachine"/> — stubbed directly in
    /// EditMode tests, backed by <see cref="AmbientRandom"/> at runtime.</summary>
    public interface IAmbientRandom
    {
        /// <summary>Uniform float in [0, 1).</summary>
        float NextFloat();

        /// <summary>Uniform int in [0, maxExclusive).</summary>
        int NextInt(int maxExclusive);
    }
}
