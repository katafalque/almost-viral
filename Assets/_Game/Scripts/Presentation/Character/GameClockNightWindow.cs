using System;
using Game.Core;

namespace Game.Presentation.Character
{
    /// <summary>
    /// SPEC-content-pacing.md §5/F2: the game clock is the day/night authority — for the
    /// bed/REST gate AND the ambient character's sleeping pose (F2's ruling: "add
    /// GameClockNightWindow : INightWindow, swap the one construction site"; the ambient
    /// swap happens in UIRootController.EnterGameplay, PLAN-room-hud-v2 Phase 5.2). The
    /// old device-local-time ruling was an arithmetic consequence of the pre-retune 1.67s
    /// night, which no longer holds at 32s/day. F2's "keep untouched" clause covers the
    /// LocalTimeNightWindow CLASS and its tests (both stay; it remains the pre-session
    /// default before a game clock exists), not its ambient wiring. The DateTime
    /// parameter is unused; night-ness is derived purely from the clock's own tick
    /// position.
    /// </summary>
    public sealed class GameClockNightWindow : INightWindow
    {
        private readonly GameClock _clock;
        private readonly DayCycleConfig _cfg;

        public GameClockNightWindow(GameClock clock, DayCycleConfig cfg)
        {
            _clock = clock;
            _cfg = cfg;
        }

        public bool IsNight(DateTime now)
        {
            return GameTime.IsNight(_clock.TotalTicks, _clock.TicksPerGameDay, _cfg);
        }
    }
}
