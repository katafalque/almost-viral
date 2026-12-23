using System;

namespace Game.Presentation.Character
{
    /// <summary>
    /// Wall-clock (device local time) night window, wrapping across midnight when
    /// startHour &gt; endHour. SPEC-pixel-pivot-phase4 §3.5 ruling: real device local time, not
    /// the game clock — a "last N ticks of the day" rule would flip the pose every ~1.25s given
    /// the project's 5-real-second game day, which is unusable for an ambient pose.
    /// </summary>
    public sealed class LocalTimeNightWindow : INightWindow
    {
        private readonly int _startHour;
        private readonly int _endHour;

        public LocalTimeNightWindow(int startHour = 22, int endHour = 6)
        {
            _startHour = startHour;
            _endHour = endHour;
        }

        public bool IsNight(DateTime now)
        {
            int h = now.Hour;
            return _startHour <= _endHour
                ? h >= _startHour && h < _endHour
                : h >= _startHour || h < _endHour;
        }
    }
}
