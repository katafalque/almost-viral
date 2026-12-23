using Game.Core;

namespace Game.Presentation.Simulation
{
    /// <summary>
    /// Read-only "peek" at the score a post would receive if published right now,
    /// without mutating GameState.
    ///
    /// Deviation from SPEC-first-playable.md §6.1: SimulationFacade.PublishPost is
    /// atomic in Game.Core — it draws the score RNG, computes the like curve, stamps
    /// PublishTickAbsolute, and registers the post for ticking all in one call. The
    /// spec wants scores generated on entry to CreatingState but the ContentPiece only
    /// published (and PublishTickAbsolute stamped) on the later "Post" tap. Rather than
    /// split Game.Core's atomic call, Presentation reproduces the exact per-post RNG
    /// stream here (same seed formula, same draw order) using Core's public static
    /// ScoreGenerator/DeterministicRng — a pure, side-effect-free duplicate of the read
    /// half of PublishPost. This is guaranteed to match the real PublishPost result
    /// bit-for-bit as long as no other post is published between the peek and the
    /// eventual publish, which the flow state machine enforces (only one Create flow
    /// can be in progress at a time; overlapping *ticking* posts are unaffected).
    /// </summary>
    public static class ScorePreviewCalculator
    {
        /// <summary>
        /// Non-negotiable (SPEC-money-gear.md §4.4): preview and actual must use
        /// identical modifiers, or the preview lies. Callers must source <paramref
        /// name="mods"/> from the same GearService.CurrentModifiers instance the facade
        /// publishes with (Facade.Gear.CurrentModifiers).
        /// </summary>
        public static ScoreTriple Peek(SimulationFacade facade, TopicDef topic, CreatorProfile profile, BalanceConfig cfg, ScoreModifiers mods)
        {
            GameState state = facade.State;
            int postIndex = state.NextPostIndex;

            ulong postSeed = (ulong)state.Seed * 0x9E3779B97F4A7C15UL
                            + (ulong)(postIndex + 1) * 0xD1B54A32D192ED03UL;
            var rng = new DeterministicRng(postSeed);

            return ScoreGenerator.Generate(state, topic, profile, cfg, mods, ref rng);
        }
    }
}
