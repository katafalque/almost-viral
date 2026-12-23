using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Creation;
using Game.Core.Scoring;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class DataValidationTests
    {
        private static TopicSO MakeTopic(string id)
        {
            var topic = ScriptableObject.CreateInstance<TopicSO>();
            var so = new SerializedObject(topic);
            so.FindProperty("_id").stringValue = id;
            so.FindProperty("_displayName").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            return topic;
        }

        // Spec test 32 (adapted to the Data layer — Phase 2 excludes Presentation, so this
        // verifies the mechanism the spec's acceptance criterion depends on: TopicCatalogSO
        // exposes exactly as many entries as are dragged into its list, with zero code changes.
        // The ViewModel projection (TopicOptionVM) is Presentation-layer work for a later phase.)
        [Test]
        public void TopicCatalogSO_WithFourTopicsDraggedIn_ExposesFourEntries_NoCodeChange()
        {
            var catalog = ScriptableObject.CreateInstance<TopicCatalogSO>();
            TopicSO[] topics =
            {
                MakeTopic("gaming"),
                MakeTopic("cooking"),
                MakeTopic("fitness"),
                MakeTopic("travel"), // the 4th topic — no code changes required to add it
            };

            var so = new SerializedObject(catalog);
            SerializedProperty listProp = so.FindProperty("_topics");
            listProp.arraySize = topics.Length;
            for (int i = 0; i < topics.Length; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = topics[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(4, catalog.Topics.Count);
            Assert.AreEqual("travel", catalog.Topics[3].Id);

            Object.DestroyImmediate(catalog);
            foreach (TopicSO t in topics) Object.DestroyImmediate(t);
        }

        // Spec test 33: BalanceConfigSO.CurveWeightsPerMille sums to 1000 and has length PostLifetimeDays.
        [Test]
        public void BalanceConfigSO_DefaultCurveWeights_SumToOneThousandAndMatchLifetimeDays()
        {
            var cfg = ScriptableObject.CreateInstance<BalanceConfigSO>();

            Assert.AreEqual(cfg.PostLifetimeDays, cfg.CurveWeightsPerMille.Length);

            int sum = 0;
            foreach (int w in cfg.CurveWeightsPerMille) sum += w;
            Assert.AreEqual(1000, sum);

            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void TopicSO_ToCore_MapsFieldsFaithfully()
        {
            var topic = MakeTopic("gaming");
            var so = new SerializedObject(topic);
            so.FindProperty("_audienceScale").floatValue = 1.10f;
            so.FindProperty("_freshnessResistance").floatValue = 1.00f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var core = topic.ToCore();

            Assert.AreEqual("gaming", core.Id);
            Assert.AreEqual(1.10f, core.AudienceScale);
            Assert.AreEqual(1.00f, core.FreshnessResistance);

            Object.DestroyImmediate(topic);
        }

        [Test]
        public void BalanceConfigSO_ToCore_MapsAllFields()
        {
            var so = ScriptableObject.CreateInstance<BalanceConfigSO>();
            var core = so.ToCore();

            Assert.AreEqual(so.PostLifetimeDays, core.PostLifetimeDays);
            Assert.AreEqual(so.FollowerReachRate, core.FollowerReachRate, 1e-9);
            Assert.AreEqual(so.TicksPerGameDay, core.TicksPerGameDay);
            Assert.AreEqual(so.CurveWeightsPerMille.Length, core.CurveWeightsPerMille.Length);

            Object.DestroyImmediate(so);
        }

        // SPEC-trends.md §9 test 21 (part 2): the shipped TrendConfig.asset matches spec
        // defaults exactly, and any (currently none) weight override references a real
        // topic in the catalog.
        [Test]
        public void DataValidation_TrendConfigAssetMatchesSpec()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TrendConfigSO>("Assets/_Game/Data/TrendConfig.asset");
            Assert.IsNotNull(cfg, "TrendConfig.asset not found at Assets/_Game/Data/TrendConfig.asset.");

            Assert.AreEqual(7, cfg.RotationPeriodDays);
            Assert.AreEqual(1.45f, cfg.OnTrendReachMultiplier);
            Assert.AreEqual(1f, cfg.DefaultTopicWeight);
            Assert.AreEqual(0, cfg.Weights.Count);

            var catalog = AssetDatabase.LoadAssetAtPath<TopicCatalogSO>("Assets/_Game/Data/TopicCatalog.asset");
            Assert.IsNotNull(catalog);

            foreach (TrendWeightEntry entry in cfg.Weights)
            {
                bool found = false;
                foreach (TopicSO topic in catalog.Topics)
                {
                    if (topic.Id == entry.TopicId) { found = true; break; }
                }
                Assert.IsTrue(found, $"weight override references unknown topic id '{entry.TopicId}'.");
            }
        }

        // SPEC-events.md §10 test 30: DataValidation_EventCatalogAssetIsWellFormed.
        [Test]
        public void DataValidation_EventCatalogAssetIsWellFormed()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<EventCatalogSO>("Assets/_Game/Data/EventCatalog.asset");
            Assert.IsNotNull(catalog, "EventCatalog.asset not found at Assets/_Game/Data/EventCatalog.asset.");

            var seenIds = new HashSet<string>();
            var seenKinds = new HashSet<EventKind>();
            bool hasFullyNeutralSkip = false;

            foreach (EventSO e in catalog.Events)
            {
                Assert.IsNotNull(e, "EventCatalog contains a null entry.");
                Assert.IsFalse(string.IsNullOrEmpty(e.Id), "an event has an empty _id.");
                Assert.IsTrue(seenIds.Add(e.Id), $"duplicate event id '{e.Id}'.");

                Assert.GreaterOrEqual(e.Choices.Count, 1, $"{e.Id}: choices below 1.");
                Assert.LessOrEqual(e.Choices.Count, 3, $"{e.Id}: choices above 3.");
                Assert.Greater(e.Weight, 0f, $"{e.Id}: weight must be > 0.");
                Assert.IsTrue(e.SkipChoiceIndex == -1 || (e.SkipChoiceIndex >= 0 && e.SkipChoiceIndex < e.Choices.Count),
                    $"{e.Id}: skipChoiceIndex out of range.");
                Assert.AreNotEqual(EventTriggerMask.None, e.Triggers, $"{e.Id}: triggers must not be None.");
                Assert.GreaterOrEqual(e.MinFollowers, 0, $"{e.Id}: minFollowers must be >= 0.");
                Assert.IsTrue(e.MaxFollowers == 0 || e.MaxFollowers > e.MinFollowers, $"{e.Id}: maxFollowers must be 0 or > minFollowers.");
                Assert.LessOrEqual(e.FromName.Length, 18, $"{e.Id}: fromName exceeds 18 chars.");
                Assert.LessOrEqual(e.BodyText.Length, 120, $"{e.Id}: bodyText exceeds 120 chars.");

                seenKinds.Add(e.Kind);

                for (int i = 0; i < e.Choices.Count; i++)
                {
                    EventChoiceEntry c = e.Choices[i];
                    Assert.IsFalse(string.IsNullOrEmpty(c.Label), $"{e.Id}: choice {i} has an empty label.");
                    Assert.LessOrEqual(c.Label.Length, 28, $"{e.Id}: choice {i} label exceeds 28 chars.");
                    Assert.LessOrEqual((c.ResultText ?? "").Length, 60, $"{e.Id}: choice {i} resultText exceeds 60 chars.");
                    Assert.GreaterOrEqual(c.NextPostReachBonusPercent, GameState.BoostPercentMin, $"{e.Id}: choice {i} boost below min.");
                    Assert.LessOrEqual(c.NextPostReachBonusPercent, GameState.BoostPercentMax, $"{e.Id}: choice {i} boost above max.");
                }

                int resolvedSkip = e.ResolvedSkipChoiceIndex;
                EventChoiceEntry skip = e.Choices[resolvedSkip];
                if (skip.FollowersDelta == 0 && skip.NextPostReachBonusPercent == 0)
                {
                    hasFullyNeutralSkip = true;
                }
            }

            foreach (EventKind kind in new[] { EventKind.Comment, EventKind.Collab, EventKind.Viral, EventKind.Hater })
            {
                Assert.IsTrue(seenKinds.Contains(kind), $"pack has no event of kind {kind}.");
            }

            Assert.IsTrue(hasFullyNeutralSkip, "pack has no fully-neutral skip choice.");
        }

        // SPEC-economy-time.md §11.3: Asset_EnergyConfigMatchesSpec retired -- the asset
        // is archived (Assets/_Game/_retired/EnergyConfig.asset.txt).

        // SPEC-content-pacing.md §9 test 12: the shipped BalanceConfig.asset matches the
        // 32.0 retune (TicksPerGameDay stays 8, so RealSecondsPerTick == 4.0).
        [Test]
        public void Asset_BalanceConfigMatchesSpec()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<BalanceConfigSO>("Assets/_Game/Data/BalanceConfig.asset");
            Assert.IsNotNull(cfg, "BalanceConfig.asset not found at Assets/_Game/Data/BalanceConfig.asset.");

            Assert.AreEqual(32.0f, cfg.RealSecondsPerGameDay);
            Assert.AreEqual(8, cfg.TicksPerGameDay);
            Assert.AreEqual(4.0f, cfg.RealSecondsPerGameDay / cfg.TicksPerGameDay);
        }

        // SPEC-events.md §10 test 31: EventCatalog_NewEventAsset_ParticipatesWithZeroCode
        // — the campaign-acceptance "add one test item of each kind with zero code" proof.
        [Test]
        public void EventCatalog_NewEventAsset_ParticipatesWithZeroCode()
        {
            var catalogAsset = AssetDatabase.LoadAssetAtPath<EventCatalogSO>("Assets/_Game/Data/EventCatalog.asset");
            Assert.IsNotNull(catalogAsset);

            var defs = new List<EventDef>(catalogAsset.ToCore());
            var synthetic = new EventDef("evt_synthetic_test_only", EventKind.Comment, 1f, EventTriggerMask.Any, 0, 0,
                "from", "body",
                new List<EventChoiceDef>
                {
                    new EventChoiceDef("A", "resultA", new EventEffects(11, 5)),
                    new EventChoiceDef("Skip", "resultSkip", new EventEffects(0, 0)),
                }, 1);
            defs.Add(synthetic);

            var catalog = new EventCatalog(defs);
            var cfg = new EventConfig { PublishTriggerChance = 1.0, DayTriggerChance = 1.0, MinTicksBetweenEvents = 0, EventHistoryLength = 6 };

            bool syntheticSeen = false;
            for (int k = 0; k < 500 && !syntheticSeen; k++)
            {
                EventDef picked = EventSelector.Roll(4242, EventTrigger.AfterPublish, k, catalog.All, cfg, 10000, new List<string>());
                if (picked != null && picked.Id == "evt_synthetic_test_only") syntheticSeen = true;
            }
            Assert.IsTrue(syntheticSeen, "synthetic event never appeared in 500 rolls.");

            catalog.TryGet("evt_synthetic_test_only", out EventDef found);
            Assert.IsNotNull(found);
            Assert.AreEqual(11, found.Choices[0].Effects.FollowersDelta);
            Assert.AreEqual(5, found.Choices[0].Effects.NextPostReachBonusPercent);
            Assert.IsTrue(found.Choices[1].Effects.IsNeutral);
        }

        // SPEC-content-scores.md §8 test 2: every FormatSO's 4 authored weights sum to
        // 750, each in [100,300]; FromAuthored inserts F=250 and the result sums to 1000.
        [Test]
        public void FormatWeights_AssetsAreValid()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FormatCatalogSO>("Assets/_Game/Data/FormatCatalog.asset");
            Assert.IsNotNull(catalog, "FormatCatalog.asset not found at Assets/_Game/Data/FormatCatalog.asset.");
            Assert.AreEqual(5, catalog.Formats.Count);

            var scoringCfg = AssetDatabase.LoadAssetAtPath<ScoringConfigSO>("Assets/_Game/Data/ScoringConfig.asset");
            Assert.IsNotNull(scoringCfg, "ScoringConfig.asset not found at Assets/_Game/Data/ScoringConfig.asset.");
            ScoringConfig cfg = scoringCfg.ToCore();

            foreach (FormatSO f in catalog.Formats)
            {
                Assert.IsNotNull(f);
                int sum = f.WeightCreativity + f.WeightVisuals + f.WeightProduction + f.WeightEngagement;
                Assert.AreEqual(750, sum, $"{f.Id}: 4 authored weights sum to {sum}, expected 750.");

                Assert.GreaterOrEqual(f.WeightCreativity, 100, f.Id);
                Assert.LessOrEqual(f.WeightCreativity, 300, f.Id);
                Assert.GreaterOrEqual(f.WeightVisuals, 100, f.Id);
                Assert.LessOrEqual(f.WeightVisuals, 300, f.Id);
                Assert.GreaterOrEqual(f.WeightProduction, 100, f.Id);
                Assert.LessOrEqual(f.WeightProduction, 300, f.Id);
                Assert.GreaterOrEqual(f.WeightEngagement, 100, f.Id);
                Assert.LessOrEqual(f.WeightEngagement, 300, f.Id);

                FormatWeights weights = FormatWeights.FromAuthored(f.WeightCreativity, f.WeightVisuals, f.WeightProduction, f.WeightEngagement, cfg);
                Assert.AreEqual(250, weights.Permille[(int)ScoreCategory.Freshness], f.Id);
                int total = 0;
                foreach (int p in weights.Permille) total += p;
                Assert.AreEqual(1000, total, f.Id);
            }
        }

        // SPEC-content-scores.md §8 test 16: FreshnessWeightPermille == 250; the five
        // format weight rows match §3.2 exactly.
        [Test]
        public void DataValidation_ScoringConfigAssetMatchesSpec()
        {
            var scoringCfg = AssetDatabase.LoadAssetAtPath<ScoringConfigSO>("Assets/_Game/Data/ScoringConfig.asset");
            Assert.IsNotNull(scoringCfg, "ScoringConfig.asset not found at Assets/_Game/Data/ScoringConfig.asset.");
            Assert.AreEqual(250, scoringCfg.FreshnessWeightPermille);

            var catalog = AssetDatabase.LoadAssetAtPath<FormatCatalogSO>("Assets/_Game/Data/FormatCatalog.asset");
            Assert.IsNotNull(catalog, "FormatCatalog.asset not found at Assets/_Game/Data/FormatCatalog.asset.");

            var expected = new Dictionary<string, (int c, int v, int p, int e)>
            {
                ["tutorial"] = (125, 175, 300, 150),
                ["vlog"] = (200, 175, 100, 275),
                ["challenge"] = (150, 200, 100, 300),
                ["review"] = (275, 125, 250, 100),
                ["story"] = (275, 200, 100, 175),
            };

            var seen = new HashSet<string>();
            foreach (FormatSO f in catalog.Formats)
            {
                Assert.IsTrue(expected.TryGetValue(f.Id, out var row), $"unexpected format id '{f.Id}'.");
                Assert.AreEqual(row.c, f.WeightCreativity, f.Id);
                Assert.AreEqual(row.v, f.WeightVisuals, f.Id);
                Assert.AreEqual(row.p, f.WeightProduction, f.Id);
                Assert.AreEqual(row.e, f.WeightEngagement, f.Id);
                seen.Add(f.Id);
            }
            foreach (string id in expected.Keys)
            {
                Assert.IsTrue(seen.Contains(id), $"missing format '{id}'.");
            }
        }

        // SPEC-content-creation.md §12 test 6: for every TopicSO, 1-2 Strong, 1-2 Weak,
        // no id in both lists. Runs over the existing (shipped) TopicSOs only this
        // dispatch (the 9 new topics are Spec E's).
        [Test]
        public void TopicAffinity_AuthoringRules()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<TopicCatalogSO>("Assets/_Game/Data/TopicCatalog.asset");
            Assert.IsNotNull(catalog);

            foreach (TopicSO topic in catalog.Topics)
            {
                Assert.GreaterOrEqual(topic.StrongFormatIds.Count, 1, topic.Id);
                Assert.LessOrEqual(topic.StrongFormatIds.Count, 2, topic.Id);
                Assert.GreaterOrEqual(topic.WeakFormatIds.Count, 1, topic.Id);
                Assert.LessOrEqual(topic.WeakFormatIds.Count, 2, topic.Id);

                foreach (string strongId in topic.StrongFormatIds)
                {
                    Assert.IsFalse(topic.WeakFormatIds.Contains(strongId), $"{topic.Id}: '{strongId}' is both Strong and Weak.");
                }
            }
        }

        // SPEC-content-gear.md §9 test 8: GearAssets_MatchSpecFGrid -- every GearSO
        // asset's 10 new values match §2's grid exactly, and its legacy
        // _cost/_axis/_baselineBonus/_varianceDelta are UNCHANGED from SPEC-money-gear.
        [Test]
        public void GearAssets_MatchSpecFGrid()
        {
            var expected = new Dictionary<string, (int bonusPoints, int capC, int capV, int capP, int capE,
                double baseC, double baseV, double baseP, double baseE, int reduction,
                long cost, ScoreAxis axis, float legacyBaseline, float varianceDelta)>
            {
                ["ringlight_t1"] = (0, 0, 1, 0, 0, 0, 0.5, 0, 0, 0, 120, ScoreAxis.Visuals, 0.3f, -0.6f),
                ["ringlight_t2"] = (1, 0, 1, 0, 0, 0, 1.1, 0, 0, 0, 480, ScoreAxis.Visuals, 0.8f, -1.3f),
                ["mic_t1"] = (1, 0, 0, 1, 0, 0, 0, 0.3, 0, 0, 150, ScoreAxis.Creativity, 0.3f, -0.6f),
                ["mic_t2"] = (2, 0, 0, 2, 0, 0, 0, 0.9, 0, 0, 600, ScoreAxis.Creativity, 0.8f, -1.3f),
                ["phone_t1"] = (1, 0, 1, 0, 0, 0, 0.3, 0, 0, 0, 180, ScoreAxis.Visuals, 0.7f, 0f),
                ["phone_t2"] = (2, 0, 1, 0, 0, 0, 0.9, 0.3, 0, 0, 720, ScoreAxis.Visuals, 1.6f, 0f),
                ["pc_t1"] = (1, 0, 0, 0, 0, 0, 0, 0, 0, 1, 210, ScoreAxis.Creativity, 0.7f, 0f),
                ["pc_t2"] = (2, 2, 0, 0, 0, 0.7, 0, 0, 0, 2, 840, ScoreAxis.Creativity, 1.6f, 0f),
            };

            foreach (KeyValuePair<string, (int bonusPoints, int capC, int capV, int capP, int capE,
                double baseC, double baseV, double baseP, double baseE, int reduction,
                long cost, ScoreAxis axis, float legacyBaseline, float varianceDelta)> kvp in expected)
            {
                var gear = AssetDatabase.LoadAssetAtPath<GearSO>($"Assets/_Game/Data/Gear/{kvp.Key}.asset");
                Assert.IsNotNull(gear, $"{kvp.Key}.asset not found.");
                var e = kvp.Value;

                Assert.AreEqual(e.bonusPoints, gear.BonusPoints, $"{kvp.Key}: bonusPoints");
                Assert.AreEqual(e.capC, gear.CapBonusCreativity, $"{kvp.Key}: capBonusCreativity");
                Assert.AreEqual(e.capV, gear.CapBonusVisuals, $"{kvp.Key}: capBonusVisuals");
                Assert.AreEqual(e.capP, gear.CapBonusProduction, $"{kvp.Key}: capBonusProduction");
                Assert.AreEqual(e.capE, gear.CapBonusEngagement, $"{kvp.Key}: capBonusEngagement");
                Assert.AreEqual(e.baseC, gear.BaselineCreativity, 1e-6, $"{kvp.Key}: baselineCreativity");
                Assert.AreEqual(e.baseV, gear.BaselineVisuals, 1e-6, $"{kvp.Key}: baselineVisuals");
                Assert.AreEqual(e.baseP, gear.BaselineProduction, 1e-6, $"{kvp.Key}: baselineProduction");
                Assert.AreEqual(e.baseE, gear.BaselineEngagement, 1e-6, $"{kvp.Key}: baselineEngagement");
                Assert.AreEqual(e.reduction, gear.StageTickReduction, $"{kvp.Key}: stageTickReduction");

                Assert.AreEqual(e.cost, gear.Cost, $"{kvp.Key}: cost");
                Assert.AreEqual(e.axis, gear.Axis, $"{kvp.Key}: axis");
                Assert.AreEqual(e.legacyBaseline, gear.BaselineBonus, $"{kvp.Key}: legacy baselineBonus");
                Assert.AreEqual(e.varianceDelta, gear.VarianceDelta, $"{kvp.Key}: varianceDelta");
            }
        }

        // SPEC-content-gear.md §9 test 9: GearAssets_ValidationRules -- cap in[0,2],
        // baseline in[0,2], points in[0,3], reduction in[0,2], T2 >= T1 field-by-field
        // in all four lines.
        [Test]
        public void GearAssets_ValidationRules()
        {
            string[] ids = { "ringlight_t1", "ringlight_t2", "mic_t1", "mic_t2", "phone_t1", "phone_t2", "pc_t1", "pc_t2" };
            var gears = new Dictionary<string, GearSO>();
            foreach (string id in ids)
            {
                var g = AssetDatabase.LoadAssetAtPath<GearSO>($"Assets/_Game/Data/Gear/{id}.asset");
                Assert.IsNotNull(g, id);
                gears[id] = g;

                Assert.GreaterOrEqual(g.BonusPoints, 0, id);
                Assert.LessOrEqual(g.BonusPoints, 3, id);
                foreach (int cap in new[] { g.CapBonusCreativity, g.CapBonusVisuals, g.CapBonusProduction, g.CapBonusEngagement })
                {
                    Assert.GreaterOrEqual(cap, 0, id);
                    Assert.LessOrEqual(cap, 2, id);
                }
                foreach (float b in new[] { g.BaselineCreativity, g.BaselineVisuals, g.BaselineProduction, g.BaselineEngagement })
                {
                    Assert.GreaterOrEqual(b, 0f, id);
                    Assert.LessOrEqual(b, 2f, id);
                }
                Assert.GreaterOrEqual(g.StageTickReduction, 0, id);
                Assert.LessOrEqual(g.StageTickReduction, 2, id);
            }

            void AssertMonotonic(string t1, string t2)
            {
                GearSO a = gears[t1], b = gears[t2];
                Assert.GreaterOrEqual(b.BonusPoints, a.BonusPoints, $"{t2} vs {t1}: bonusPoints");
                Assert.GreaterOrEqual(b.CapBonusCreativity, a.CapBonusCreativity, $"{t2} vs {t1}: capC");
                Assert.GreaterOrEqual(b.CapBonusVisuals, a.CapBonusVisuals, $"{t2} vs {t1}: capV");
                Assert.GreaterOrEqual(b.CapBonusProduction, a.CapBonusProduction, $"{t2} vs {t1}: capP");
                Assert.GreaterOrEqual(b.CapBonusEngagement, a.CapBonusEngagement, $"{t2} vs {t1}: capE");
                Assert.GreaterOrEqual(b.BaselineCreativity, a.BaselineCreativity, $"{t2} vs {t1}: baseC");
                Assert.GreaterOrEqual(b.BaselineVisuals, a.BaselineVisuals, $"{t2} vs {t1}: baseV");
                Assert.GreaterOrEqual(b.BaselineProduction, a.BaselineProduction, $"{t2} vs {t1}: baseP");
                Assert.GreaterOrEqual(b.BaselineEngagement, a.BaselineEngagement, $"{t2} vs {t1}: baseE");
                Assert.GreaterOrEqual(b.StageTickReduction, a.StageTickReduction, $"{t2} vs {t1}: reduction");
            }

            AssertMonotonic("ringlight_t1", "ringlight_t2");
            AssertMonotonic("mic_t1", "mic_t2");
            AssertMonotonic("phone_t1", "phone_t2");
            AssertMonotonic("pc_t1", "pc_t2");
        }

        // SPEC-content-mastery.md §10 test 1: TopicCatalog_HasTwelveTopicsInPinnedOrder --
        // 12 assets, ids and order exactly §2; the 3 existing ids/scales/resistances
        // UNCHANGED.
        [Test]
        public void TopicCatalog_HasTwelveTopicsInPinnedOrder()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<TopicCatalogSO>("Assets/_Game/Data/TopicCatalog.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(12, catalog.Topics.Count);

            string[] pinnedOrder =
            {
                "gaming", "cooking", "fitness", "comedy", "tech", "fashion",
                "music", "travel", "art", "study", "pets", "cozy",
            };
            for (int i = 0; i < pinnedOrder.Length; i++)
            {
                Assert.AreEqual(pinnedOrder[i], catalog.Topics[i].Id, $"index {i}");
            }

            Assert.AreEqual(1.10f, catalog.Topics[0].AudienceScale);
            Assert.AreEqual(1.00f, catalog.Topics[1].AudienceScale);
            Assert.AreEqual(0.95f, catalog.Topics[2].AudienceScale);
            Assert.AreEqual(1.00f, catalog.Topics[0].FreshnessResistance);
            Assert.AreEqual(1.00f, catalog.Topics[1].FreshnessResistance);
            Assert.AreEqual(1.00f, catalog.Topics[2].FreshnessResistance);
        }

        // SPEC-content-mastery.md §10 test 2: TopicRoster_AudienceScaleSumIsTwelve.
        [Test]
        public void TopicRoster_AudienceScaleSumIsTwelve()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<TopicCatalogSO>("Assets/_Game/Data/TopicCatalog.asset");
            Assert.IsNotNull(catalog);

            double sum = 0;
            foreach (TopicSO topic in catalog.Topics)
            {
                sum += topic.AudienceScale;
                Assert.AreEqual(1.0f, topic.FreshnessResistance, topic.Id);
            }
            Assert.AreEqual(12.00, sum, 1e-5);
        }

        // SPEC-content-mastery.md §10 test 3: TopicAffinity_RowsMatchSpecE -- the 12
        // Strong/Weak rows verbatim; tallies 24 Strong / 12 Weak; no id in both lists.
        [Test]
        public void TopicAffinity_RowsMatchSpecE()
        {
            var expected = new Dictionary<string, (string[] strong, string[] weak)>
            {
                ["gaming"] = (new[] { "challenge", "review" }, new[] { "story" }),
                ["cooking"] = (new[] { "tutorial", "vlog" }, new[] { "challenge" }),
                ["fitness"] = (new[] { "tutorial", "challenge" }, new[] { "review" }),
                ["comedy"] = (new[] { "challenge", "vlog" }, new[] { "review" }),
                ["tech"] = (new[] { "review", "tutorial" }, new[] { "vlog" }),
                ["fashion"] = (new[] { "story", "vlog" }, new[] { "tutorial" }),
                ["music"] = (new[] { "story", "challenge" }, new[] { "tutorial" }),
                ["travel"] = (new[] { "vlog", "story" }, new[] { "review" }),
                ["art"] = (new[] { "tutorial", "story" }, new[] { "challenge" }),
                ["study"] = (new[] { "tutorial", "review" }, new[] { "vlog" }),
                ["pets"] = (new[] { "vlog", "challenge" }, new[] { "review" }),
                ["cozy"] = (new[] { "vlog", "story" }, new[] { "challenge" }),
            };

            var catalog = AssetDatabase.LoadAssetAtPath<TopicCatalogSO>("Assets/_Game/Data/TopicCatalog.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(expected.Count, catalog.Topics.Count);

            var strongTally = new Dictionary<string, int>();
            var weakTally = new Dictionary<string, int>();
            int strongTotal = 0;
            int weakTotal = 0;

            foreach (TopicSO topic in catalog.Topics)
            {
                Assert.IsTrue(expected.TryGetValue(topic.Id, out var row), $"unexpected topic id '{topic.Id}'.");
                CollectionAssert.AreEqual(row.strong, topic.StrongFormatIds, topic.Id);
                CollectionAssert.AreEqual(row.weak, topic.WeakFormatIds, topic.Id);

                foreach (string id in topic.StrongFormatIds)
                {
                    Assert.IsFalse(topic.WeakFormatIds.Contains(id), $"{topic.Id}: '{id}' in both lists.");
                    strongTally.TryGetValue(id, out int c);
                    strongTally[id] = c + 1;
                    strongTotal++;
                }
                foreach (string id in topic.WeakFormatIds)
                {
                    weakTally.TryGetValue(id, out int c);
                    weakTally[id] = c + 1;
                    weakTotal++;
                }
            }

            Assert.AreEqual(24, strongTotal);
            Assert.AreEqual(12, weakTotal);
        }

        // SPEC-content-creation.md §12 test 20 (asset pin, CARD-PACK-v1): the shipped
        // OpportunityCardCatalog.asset holds all 12 cards (5 launch + 7 pack). Every
        // card's Freshness delta is 0, ReachPercent in [-50,100], pool-card weight > 0,
        // exactly one IsSkip, all 12 ids unique. The 7 pack cards' BodyText matches
        // CARD-PACK-v1.md verbatim (the EVENT-PACK text-fidelity precedent).
        [Test]
        public void DataValidation_OpportunityCardCatalogAssetHasTwelveValidCards()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<OpportunityCardCatalogSO>("Assets/_Game/Data/OpportunityCardCatalog.asset");
            Assert.IsNotNull(catalog, "OpportunityCardCatalog.asset not found at Assets/_Game/Data/OpportunityCardCatalog.asset.");

            List<OpportunityCardDef> defs = catalog.ToCore().ToList();
            Assert.AreEqual(12, defs.Count, "catalog must hold 12 cards (5 launch + 7 CARD-PACK-v1).");

            var seenIds = new HashSet<string>();
            int skipCount = 0;
            foreach (OpportunityCardDef def in defs)
            {
                Assert.IsNotNull(def);
                Assert.IsFalse(string.IsNullOrEmpty(def.Id), "a card has an empty id.");
                Assert.IsTrue(seenIds.Add(def.Id), $"duplicate card id '{def.Id}'.");

                Assert.AreEqual(0, def.CategoryDelta[(int)ScoreCategory.Freshness], $"{def.Id}: Freshness delta must be 0.");
                Assert.GreaterOrEqual(def.ReachPercent, -50, $"{def.Id}: ReachPercent below -50.");
                Assert.LessOrEqual(def.ReachPercent, 100, $"{def.Id}: ReachPercent above 100.");

                if (def.IsSkip)
                {
                    skipCount++;
                }
                else
                {
                    Assert.Greater(def.Weight, 0f, $"{def.Id}: pool card weight must be > 0.");
                }
            }
            Assert.AreEqual(1, skipCount, "catalog must contain exactly one IsSkip card.");

            // CARD-PACK-v1.md's 7 new cards, BodyText verbatim (Id -> Title, Body, Triggers,
            // RequiredFormatId, MinFollowers, deltaC/V/P/E, ReachPercent, Weight).
            var expected = new Dictionary<string, (string title, string body, OpportunityTrigger triggers,
                string reqFormat, int minFollowers, int dc, int dv, int dp, int de, int reach, float weight)>
            {
                ["card_golden_hour"] = ("Golden hour!",
                    "The light outside is perfect right now. Drop everything and shoot. +2 Visuals, −1 Production.",
                    OpportunityTrigger.Always, "", 0, 0, 2, -1, 0, 0, 1.0f),
                ["card_collab_cameo"] = ("A friend drops by",
                    "A creator friend offers a quick cameo. Fun, but it derails the plan. +1 Creativity, +1 Engagement, −1 Production.",
                    OpportunityTrigger.Always, "", 500, 1, 0, -1, 1, 0, 0.8f),
                ["card_deep_cut"] = ("Go niche",
                    "You've covered this before — so go deeper than anyone else would. +2 Creativity, −1 Engagement, −10% reach.",
                    OpportunityTrigger.RequiresLowFreshness, "", 0, 2, 0, 0, -1, -10, 0.9f),
                ["card_total_rewrite"] = ("Scrap the script",
                    "It's not good enough. Start the writing over from zero. +2 Creativity, −1 Visuals, −1 Production.",
                    OpportunityTrigger.RequiresHighEffort, "", 0, 2, -1, -1, 0, 0, 0.8f),
                ["card_stock_footage"] = ("Pad it out",
                    "Fill the gaps with slick stock footage. Polished, but it's not really *you*. +2 Production, −2 Creativity.",
                    OpportunityTrigger.Always, "", 0, -2, 0, 2, 0, 0, 0.9f),
                ["card_ride_the_wave"] = ("Name-drop the trend",
                    "Your topic isn't trending — but you can still reference what is. +1 Engagement, −1 Creativity, +10% reach.",
                    OpportunityTrigger.RequiresOffTrend, "", 0, -1, 0, 0, 1, 10, 0.8f),
                ["card_slow_zoom"] = ("Dramatic zooms",
                    "Slow zooms. Moody pauses. Cinema. +1 Visuals, +1 Engagement, −1 Production.",
                    OpportunityTrigger.Always, "story", 0, 0, 1, -1, 1, 0, 0.7f),
            };

            foreach (KeyValuePair<string, (string title, string body, OpportunityTrigger triggers, string reqFormat,
                int minFollowers, int dc, int dv, int dp, int de, int reach, float weight)> kvp in expected)
            {
                OpportunityCardDef def = defs.FirstOrDefault(d => d.Id == kvp.Key);
                Assert.IsNotNull(def, $"expected pack card '{kvp.Key}' not found in catalog.");
                var e = kvp.Value;

                Assert.AreEqual(e.title, def.Title, $"{kvp.Key}: title");
                Assert.AreEqual(e.body, def.BodyText, $"{kvp.Key}: bodyText must match CARD-PACK-v1.md verbatim.");
                Assert.AreEqual(e.triggers, def.Triggers, $"{kvp.Key}: triggers");
                Assert.AreEqual(e.reqFormat, def.RequiredFormatId, $"{kvp.Key}: requiredFormatId");
                Assert.AreEqual(e.minFollowers, def.MinFollowers, $"{kvp.Key}: minFollowers");
                Assert.AreEqual(0, def.MaxFollowers, $"{kvp.Key}: maxFollowers");
                Assert.AreEqual(e.dc, def.CategoryDelta[(int)ScoreCategory.Creativity], $"{kvp.Key}: deltaCreativity");
                Assert.AreEqual(e.dv, def.CategoryDelta[(int)ScoreCategory.Visuals], $"{kvp.Key}: deltaVisuals");
                Assert.AreEqual(e.dp, def.CategoryDelta[(int)ScoreCategory.Production], $"{kvp.Key}: deltaProduction");
                Assert.AreEqual(e.de, def.CategoryDelta[(int)ScoreCategory.Engagement], $"{kvp.Key}: deltaEngagement");
                Assert.AreEqual(e.reach, def.ReachPercent, $"{kvp.Key}: reachPercent");
                Assert.AreEqual(e.weight, def.Weight, 1e-6, $"{kvp.Key}: weight");
                Assert.IsFalse(def.IsSkip, $"{kvp.Key}: must not be the skip card.");
            }

            // Skip-last convention: OpportunityCardSelector.Eligible ignores catalog
            // position (it filters IsSkip regardless of index), but the shipped asset
            // keeps card_ship_it last-listed for readability.
            Assert.IsTrue(defs[defs.Count - 1].IsSkip, "card_ship_it should remain the catalog's last-listed entry.");
            Assert.AreEqual("card_ship_it", defs[defs.Count - 1].Id);
        }
    }
}
