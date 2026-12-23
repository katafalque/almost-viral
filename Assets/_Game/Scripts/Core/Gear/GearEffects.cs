using System.Collections.Generic;
using Game.Core.Creation;

namespace Game.Core
{
    /// <summary>See SPEC-money-gear.md §4.2/§6 and SPEC-content-gear.md §2/§5.</summary>
    public static class GearEffects
    {
        /// <summary>
        /// Highest owned tier per line only (tiers replace, they do not stack); cross-line
        /// effects on the same axis do stack. Unresolvable ids are skipped silently (S9
        /// semantics — an unknown id is inert, not an error).
        /// </summary>
        public static ScoreModifiers Aggregate(IReadOnlyList<string> ownedIds, GearCatalog catalog)
        {
            var bestPerLine = new Dictionary<string, GearDef>();

            foreach (string id in ownedIds)
            {
                if (!catalog.TryGet(id, out GearDef def)) continue;

                if (!bestPerLine.TryGetValue(def.LineId, out GearDef current) || def.Tier > current.Tier)
                {
                    bestPerLine[def.LineId] = def;
                }
            }

            double cBase = 0, vBase = 0, cVar = 0, vVar = 0;
            foreach (GearDef def in bestPerLine.Values)
            {
                if (def.Axis == ScoreAxis.Creativity)
                {
                    cBase += def.BaselineBonus;
                    cVar += def.VarianceDelta;
                }
                else
                {
                    vBase += def.BaselineBonus;
                    vVar += def.VarianceDelta;
                }
            }

            return new ScoreModifiers(cBase, vBase, cVar, vVar);
        }

        /// <summary>
        /// SPEC-content-gear.md §2/§5: the plan-path aggregator, sharing the same
        /// highest-tier-per-line pass as Aggregate. BonusPoints/CategoryCapBonus/
        /// CategoryBaselineBonus SUM across lines; StageTickReduction takes the MAXIMUM
        /// across lines (never the sum, so a future second speed item cannot compound
        /// into a free session), then clamps to CreationTicks.MaxReduction (mirrors
        /// CreationConfig.MaxStageTickReduction = 2). Unresolvable ids are skipped
        /// silently (S9 semantics).
        /// </summary>
        public static EffortModifiers AggregateEffort(IReadOnlyList<string> ownedIds, GearCatalog catalog)
        {
            var bestPerLine = new Dictionary<string, GearDef>();

            foreach (string id in ownedIds)
            {
                if (!catalog.TryGet(id, out GearDef def)) continue;

                if (!bestPerLine.TryGetValue(def.LineId, out GearDef current) || def.Tier > current.Tier)
                {
                    bestPerLine[def.LineId] = def;
                }
            }

            int bonusPoints = 0;
            var capBonus = new int[5];
            var baselineBonus = new double[5];
            int stageTickReduction = 0;

            foreach (GearDef def in bestPerLine.Values)
            {
                bonusPoints += def.BonusPoints;
                for (int i = 0; i < 5; i++)
                {
                    capBonus[i] += def.CategoryCapBonus[i];
                    baselineBonus[i] += def.CategoryBaselineBonus[i];
                }
                if (def.StageTickReduction > stageTickReduction) stageTickReduction = def.StageTickReduction;
            }

            if (stageTickReduction > CreationTicks.MaxReduction) stageTickReduction = CreationTicks.MaxReduction;

            return new EffortModifiers(bonusPoints, capBonus, baselineBonus, stageTickReduction);
        }
    }
}
