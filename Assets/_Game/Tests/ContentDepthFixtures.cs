using System.Collections.Generic;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Scoring;

namespace Game.Tests
{
    /// <summary>
    /// Shared worked-example fixtures for SPEC-content-scores.md / SPEC-content-creation.md
    /// (the 5 launch formats + the 3 shipped topics' affinity rows), constructed as pure
    /// Core values so ScoringTests/CreationTests don't each hand-roll the same tables.
    /// </summary>
    internal static class ContentDepthFixtures
    {
        public static FormatDef Tutorial(ScoringConfig cfg = null)
        {
            cfg ??= ScoringConfig.Default();
            var bias = new double[5];
            bias[(int)ScoreCategory.Production] = 0.5;
            bias[(int)ScoreCategory.Engagement] = -0.5;
            return new FormatDef("tutorial", FormatWeights.FromAuthored(125, 175, 300, 150, cfg), bias);
        }

        public static FormatDef Vlog(ScoringConfig cfg = null)
        {
            cfg ??= ScoringConfig.Default();
            var bias = new double[5];
            bias[(int)ScoreCategory.Production] = -0.3;
            bias[(int)ScoreCategory.Engagement] = 0.5;
            return new FormatDef("vlog", FormatWeights.FromAuthored(200, 175, 100, 275, cfg), bias);
        }

        public static FormatDef Challenge(ScoringConfig cfg = null)
        {
            cfg ??= ScoringConfig.Default();
            var bias = new double[5];
            bias[(int)ScoreCategory.Production] = -0.5;
            bias[(int)ScoreCategory.Engagement] = 0.5;
            return new FormatDef("challenge", FormatWeights.FromAuthored(150, 200, 100, 300, cfg), bias);
        }

        public static FormatDef Review(ScoringConfig cfg = null)
        {
            cfg ??= ScoringConfig.Default();
            var bias = new double[5];
            bias[(int)ScoreCategory.Production] = 0.3;
            bias[(int)ScoreCategory.Engagement] = -0.5;
            return new FormatDef("review", FormatWeights.FromAuthored(275, 125, 250, 100, cfg), bias);
        }

        public static FormatDef Story(ScoringConfig cfg = null)
        {
            cfg ??= ScoringConfig.Default();
            var bias = new double[5];
            return new FormatDef("story", FormatWeights.FromAuthored(275, 200, 100, 175, cfg), bias);
        }

        public static IEnumerable<FormatDef> AllFormats(ScoringConfig cfg = null)
        {
            cfg ??= ScoringConfig.Default();
            yield return Tutorial(cfg);
            yield return Vlog(cfg);
            yield return Challenge(cfg);
            yield return Review(cfg);
            yield return Story(cfg);
        }

        public static FormatCatalog Catalog(ScoringConfig cfg = null)
        {
            return new FormatCatalog(AllFormats(cfg));
        }

        // SPEC-content-creation.md §4.2: the 3 shipped topics' affinity rows, authored
        // per the launch matrix.
        public static TopicDef Gaming() => new TopicDef("gaming", 1.10f, 1.00f,
            new[] { "challenge", "review" }, new[] { "story" });

        public static TopicDef Cooking() => new TopicDef("cooking", 1.00f, 1.00f,
            new[] { "tutorial", "vlog" }, new[] { "challenge" });

        public static TopicDef Fitness() => new TopicDef("fitness", 0.95f, 1.00f,
            new[] { "tutorial", "challenge" }, new[] { "review" });

        // Provisional (not a shipped TopicSO in this dispatch), used only where a test's
        // worked example needs it (SPEC-content-creation.md §9's Creation 3/4 use "comedy").
        public static TopicDef Comedy() => new TopicDef("comedy", 1.05f, 1.00f,
            new[] { "challenge", "vlog" }, new[] { "review" });

        public static Dictionary<string, TopicDef> TopicsById()
        {
            return new Dictionary<string, TopicDef>
            {
                ["gaming"] = Gaming(),
                ["cooking"] = Cooking(),
                ["fitness"] = Fitness(),
                ["comedy"] = Comedy(),
            };
        }
    }
}
