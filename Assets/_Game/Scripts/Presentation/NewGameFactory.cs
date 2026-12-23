using Game.Core;

namespace Game.Presentation
{
    /// <summary>
    /// Builds a pristine <see cref="GameState"/> for New Game (SPEC-title-screen.md §6.3).
    /// Pure, no UnityEngine reference — lives in Game.Presentation (not Game.Core, which
    /// this spec must not change) so it stays EditMode-testable (T10-T12).
    /// </summary>
    public static class NewGameFactory
    {
        public static GameState CreateFreshState(int seed, CreatorProfile profile)
        {
            return new GameState
            {
                Seed = seed,
                Followers = profile.StartingFollowers,
            };
        }

        /// <summary>
        /// SPEC-money-gear.md §6: grants the starting wallet balance. The 2-arg overload
        /// above is left alone (Cash stays 0) so title-screen tests T10-T12 stay
        /// unmodified; GameBootstrap calls this 3-arg version.
        /// </summary>
        public static GameState CreateFreshState(int seed, CreatorProfile profile, EconomyConfig eco)
        {
            GameState state = CreateFreshState(seed, profile);
            state.Cash = eco.StartingCash;
            return state;
        }

        /// <summary>
        /// SPEC-content-identity.md §6: the 4-arg overload. The 2-/3-arg overloads above
        /// are untouched, so title-screen tests T10-T12 stay unmodified. The first-run
        /// set does NOT start the rename cooldown (LastUsernameChangeTick stays -1) —
        /// only a later Profile rename does.
        /// </summary>
        public static GameState CreateFreshState(int seed, CreatorProfile profile, EconomyConfig eco, string username)
        {
            GameState state = CreateFreshState(seed, profile, eco);
            state.Username = string.IsNullOrEmpty(username) ? GameState.DefaultUsername : username;
            return state;
        }

        /// <summary>
        /// SPEC-content-pacing.md §5/§6: the "new 4-arg CreateFreshState(..., DayCycleConfig)"
        /// each spec envisioned independently collide on the same trailing slot (Spec A's
        /// 4th arg is a username string, Spec B's is a DayCycleConfig) — both dispatched
        /// in the same phase, so this 5-arg overload is the one GameBootstrap actually
        /// calls, combining both: username (Spec A) + starting the clock at
        /// DayCycleConfig.WakeTickOfDay instead of midnight (Spec B). dayCycle may be
        /// null (defensive, e.g. an unwired asset) -&gt; ClockTotalTicks stays 0, matching
        /// pre-Spec-B behaviour.
        /// </summary>
        public static GameState CreateFreshState(int seed, CreatorProfile profile, EconomyConfig eco, string username, DayCycleConfig dayCycle)
        {
            GameState state = CreateFreshState(seed, profile, eco, username);
            if (dayCycle != null) state.ClockTotalTicks = dayCycle.WakeTickOfDay;
            return state;
        }
    }
}
