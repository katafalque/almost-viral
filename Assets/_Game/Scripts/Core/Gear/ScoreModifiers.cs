namespace Game.Core
{
    /// <summary>
    /// Additive adjustments to the score-generator inputs. See SPEC-money-gear.md §4.4.
    /// </summary>
    public readonly struct ScoreModifiers
    {
        public readonly double CreativityBaselineBonus;
        public readonly double VisualsBaselineBonus;
        public readonly double CreativityVarianceDelta;
        public readonly double VisualsVarianceDelta;

        public static readonly ScoreModifiers None = default;

        public ScoreModifiers(double creativityBaselineBonus, double visualsBaselineBonus, double creativityVarianceDelta, double visualsVarianceDelta)
        {
            CreativityBaselineBonus = creativityBaselineBonus;
            VisualsBaselineBonus = visualsBaselineBonus;
            CreativityVarianceDelta = creativityVarianceDelta;
            VisualsVarianceDelta = visualsVarianceDelta;
        }
    }
}
