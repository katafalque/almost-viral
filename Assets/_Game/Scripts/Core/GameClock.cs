using System;

namespace Game.Core
{
    /// <summary>
    /// The one authoritative time source. Nothing else should call Time.deltaTime
    /// for simulation purposes.
    /// </summary>
    public sealed class GameClock
    {
        /// <summary>Bounds a worst-case stall; free insurance for offline catch-up later.</summary>
        public const int MaxTicksPerAdvance = 64;

        private double _accumulatedSeconds;

        public double RealSecondsPerGameDay { get; }
        public int TicksPerGameDay { get; }
        public double RealSecondsPerTick => RealSecondsPerGameDay / TicksPerGameDay;
        public int TotalTicks { get; private set; }
        public int CurrentDay => TotalTicks / TicksPerGameDay;
        public bool IsPaused { get; set; }
        public float Speed { get; set; } = 1.0f;

        public event Action<int> Ticked;
        public event Action<int> DayAdvanced;

        public GameClock(double realSecondsPerGameDay, int ticksPerGameDay)
        {
            RealSecondsPerGameDay = realSecondsPerGameDay;
            TicksPerGameDay = ticksPerGameDay;
        }

        /// <summary>
        /// Places the clock at a saved absolute tick. Fires no events. Must be called
        /// before any Advance(); throws InvalidOperationException if TotalTicks != 0.
        /// Throws ArgumentOutOfRangeException if totalTicks &lt; 0.
        /// </summary>
        public void RestoreTo(int totalTicks)
        {
            if (TotalTicks != 0)
            {
                throw new InvalidOperationException("RestoreTo can only be called before any ticks have been advanced.");
            }
            if (totalTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalTicks), "totalTicks must be >= 0.");
            }
            TotalTicks = totalTicks;
        }

        public void Advance(double realDeltaSeconds)
        {
            if (IsPaused) return;

            _accumulatedSeconds += realDeltaSeconds * Speed;
            double secondsPerTick = RealSecondsPerTick;
            int ticksThisCall = 0;

            while (_accumulatedSeconds >= secondsPerTick && ticksThisCall < MaxTicksPerAdvance)
            {
                _accumulatedSeconds -= secondsPerTick;
                TotalTicks++;
                ticksThisCall++;

                Ticked?.Invoke(TotalTicks);

                if (TotalTicks % TicksPerGameDay == 0)
                {
                    DayAdvanced?.Invoke(CurrentDay);
                }
            }
        }

        /// <summary>
        /// SPEC-energy.md §5.2: drives offline catch-up. Fires Ticked/DayAdvanced for
        /// exactly the returned number of ticks, identically to online Advance() —
        /// ignores IsPaused and Speed, and never touches the sub-tick accumulator (so it
        /// cannot leave a stall parked there the way feeding Advance() a huge elapsed-
        /// seconds value would, see GameClockTests.Advance_LongStall…). Clamps the
        /// requested tick count to [0, MaxTicksPerAdvance] and returns the number
        /// actually advanced.
        /// </summary>
        public int AdvanceTicks(int ticks)
        {
            int clamped = ticks < 0 ? 0 : ticks > MaxTicksPerAdvance ? MaxTicksPerAdvance : ticks;

            for (int i = 0; i < clamped; i++)
            {
                TotalTicks++;
                Ticked?.Invoke(TotalTicks);

                if (TotalTicks % TicksPerGameDay == 0)
                {
                    DayAdvanced?.Invoke(CurrentDay);
                }
            }

            return clamped;
        }
    }
}
