using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Mirrors DayTintConfig. SPEC-economy-time.md §8.2: 8 authored colours, one per
    /// tickOfDay -- a designer can shift sunset by one slot with no code change.
    /// OnValidate enforces the palette-preservation guard the plan asked for (alpha
    /// &lt;= 0.40, so the room's palette is never overwhelmed) and the length ==
    /// TicksPerGameDay invariant (mirrors MigrationV5ToV6.AssumedTicksPerGameDay's own
    /// "frozen project invariant, GameClock.MaxTicksPerAdvance pins it" precedent — no
    /// BalanceConfig asset reference needed here).
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Day Tint Config", fileName = "DayTintConfig")]
    public sealed class DayTintConfigSO : ScriptableObject
    {
        private const int TicksPerGameDay = 8;
        private const float MaxAlpha = 0.40f;

        [SerializeField] private Color[] _byTickOfDay = new Color[TicksPerGameDay]
        {
            new Color(38f / 255f, 48f / 255f, 92f / 255f, 0.36f),
            new Color(38f / 255f, 48f / 255f, 92f / 255f, 0.34f),
            new Color(255f / 255f, 196f / 255f, 128f / 255f, 0.14f),
            new Color(255f / 255f, 214f / 255f, 160f / 255f, 0.06f),
            new Color(0f, 0f, 0f, 0.00f),
            new Color(255f / 255f, 236f / 255f, 200f / 255f, 0.04f),
            new Color(255f / 255f, 138f / 255f, 92f / 255f, 0.18f),
            new Color(46f / 255f, 56f / 255f, 100f / 255f, 0.28f),
        };

        public Color[] ByTickOfDay => _byTickOfDay;

        public DayTintConfig ToCore()
        {
            var byTick = new Rgba32[_byTickOfDay.Length];
            for (int i = 0; i < _byTickOfDay.Length; i++)
            {
                Color c = _byTickOfDay[i];
                byTick[i] = new Rgba32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f), (byte)Mathf.RoundToInt(c.b * 255f), c.a);
            }
            return new DayTintConfig { ByTickOfDay = byTick };
        }

        private void OnValidate()
        {
            if (_byTickOfDay == null || _byTickOfDay.Length != TicksPerGameDay)
            {
                Debug.LogError($"DayTintConfigSO '{name}': _byTickOfDay.Length must be {TicksPerGameDay}.", this);
                return;
            }

            for (int i = 0; i < _byTickOfDay.Length; i++)
            {
                if (_byTickOfDay[i].a > MaxAlpha)
                {
                    Debug.LogError($"DayTintConfigSO '{name}': _byTickOfDay[{i}].a ({_byTickOfDay[i].a}) exceeds the {MaxAlpha} palette-preservation guard.", this);
                }
            }
        }
    }
}
