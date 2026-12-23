namespace Game.Core
{
    /// <summary>SPEC-economy-time.md §8.2: a pure RGBA colour, alpha in [0,1]. No
    /// UnityEngine reference — Game.Data's DayTintConfigSO maps to/from UnityEngine.Color.</summary>
    public readonly struct Rgba32
    {
        public readonly byte R;
        public readonly byte G;
        public readonly byte B;
        public readonly float A;

        public Rgba32(byte r, byte g, byte b, float a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    /// <summary>SPEC-economy-time.md §8.2: 8 authored colours, one per tickOfDay, keyed
    /// on tickOfDay rather than DayPhase so a designer can shift sunset by one slot
    /// without code and the palette survives any future TicksPerGameDay change by
    /// construction (DayTint.For indexes modulo length).</summary>
    public sealed class DayTintConfig
    {
        public Rgba32[] ByTickOfDay;

        public static DayTintConfig Default()
        {
            return new DayTintConfig
            {
                ByTickOfDay = new[]
                {
                    new Rgba32(38, 48, 92, 0.36f),    // 0 -- 00:00
                    new Rgba32(38, 48, 92, 0.34f),    // 1 -- 03:00
                    new Rgba32(255, 196, 128, 0.14f),  // 2 -- 06:00
                    new Rgba32(255, 214, 160, 0.06f),  // 3 -- 09:00
                    new Rgba32(0, 0, 0, 0.00f),        // 4 -- 12:00, the art exactly as authored
                    new Rgba32(255, 236, 200, 0.04f),  // 5 -- 15:00
                    new Rgba32(255, 138, 92, 0.18f),   // 6 -- 18:00
                    new Rgba32(46, 56, 100, 0.28f),    // 7 -- 21:00
                },
            };
        }
    }

    public static class DayTint
    {
        public static Rgba32 For(DayTintConfig cfg, int tickOfDay)
        {
            int len = cfg.ByTickOfDay.Length;
            int idx = ((tickOfDay % len) + len) % len;
            return cfg.ByTickOfDay[idx];
        }
    }
}
