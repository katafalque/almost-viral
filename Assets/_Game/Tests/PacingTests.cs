using System.Collections.Generic;
using Game.Core;
using Game.Core.Saves;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-content-pacing.md §9 (tests 1-10, 13-22; tests 11-12 are DataValidationTests).
    public class PacingTests
    {
        private static List<TopicDef> Topics() => new List<TopicDef>
        {
            new TopicDef("gaming", 1.10f, 1.00f),
            new TopicDef("cooking", 1.00f, 1.00f),
            new TopicDef("fitness", 0.95f, 1.00f),
        };

        private static CreatorProfile Profile() => new CreatorProfile
        {
            StartingFollowers = 100,
            CreativityBaseline = 6.0,
            VisualsBaseline = 5.6,
            ScoreVariance = 4.0,
        };

        // The retuned shipped value (32.0) — Default() stays the frozen fixture per
        // project policy, so this test constructs the shipped number inline.
        private static BalanceConfig RetunedBalance()
        {
            BalanceConfig cfg = BalanceConfig.Default();
            cfg.RealSecondsPerGameDay = 32.0;
            return cfg;
        }

        private static SimulationFacade MakeFacade(GameState state, BalanceConfig balCfg = null, DayCycleConfig dayCycle = null)
        {
            return new SimulationFacade(state, balCfg ?? RetunedBalance(), Profile(), Topics(),
                EconomyConfig.Default(), null, null, null, null, null, null,
                dayCycle ?? DayCycleConfig.Default());
        }

        private static string WriteEnvelope(GameState state, BalanceConfig cfg)
        {
            var env = new SaveEnvelope
            {
                SchemaVersion = SaveService.CurrentSchemaVersion,
                SavedAtUnixMs = 1755878400000L,
                TicksPerGameDay = cfg.TicksPerGameDay,
                State = state,
            };
            return JsonWriter.Write(SaveCodec.Write(env), pretty: true);
        }

        // ---- GameTime (tests 1-3) ----

        [Test]
        public void GameTime_TickAndHour()
        {
            Assert.AreEqual(2, GameTime.TickOfDay(10, 8));
            Assert.AreEqual(6, GameTime.HourOfDay(10, 8));

            Assert.AreEqual(7, GameTime.TickOfDay(15, 8));
            Assert.AreEqual(21, GameTime.HourOfDay(15, 8));

            Assert.AreEqual(0, GameTime.TickOfDay(16, 8));
            Assert.AreEqual(0, GameTime.HourOfDay(16, 8));
        }

        [Test]
        public void GameTime_IsNight()
        {
            DayCycleConfig cfg = DayCycleConfig.Default();

            Assert.IsTrue(GameTime.IsNight(7, 8, cfg));
            Assert.IsTrue(GameTime.IsNight(8, 8, cfg));  // tickOfDay 0
            Assert.IsTrue(GameTime.IsNight(9, 8, cfg));  // tickOfDay 1

            Assert.IsFalse(GameTime.IsNight(2, 8, cfg));
            Assert.IsFalse(GameTime.IsNight(3, 8, cfg));
            Assert.IsFalse(GameTime.IsNight(4, 8, cfg));
            Assert.IsFalse(GameTime.IsNight(5, 8, cfg));
            Assert.IsFalse(GameTime.IsNight(6, 8, cfg));
        }

        [Test]
        public void GameTime_TicksUntilTickOfDay()
        {
            Assert.AreEqual(3, GameTime.TicksUntilTickOfDay(15, 8, 2));
            Assert.AreEqual(8, GameTime.TicksUntilTickOfDay(10, 8, 2)); // never 0
            Assert.AreEqual(1, GameTime.TicksUntilTickOfDay(17, 8, 2));
        }

        // ---- Burnout arithmetic (tests 4-6) ----

        [Test]
        public void Burnout_KFromRollingWindow()
        {
            DayCycleConfig cfg = DayCycleConfig.Default();

            var stateOne = new GameState { Posts = { new ContentPiece { PostIndex = 0, PublishTickAbsolute = 5 } } };
            var clockOne = new GameClock(32.0, 8);
            var pacingOne = new PacingService(stateOne, clockOne, cfg);
            clockOne.AdvanceTicks(12);
            Assert.AreEqual(1, pacingOne.PostsInBurnoutWindow);

            var stateTwo = new GameState { Posts = { new ContentPiece { PostIndex = 0, PublishTickAbsolute = 5 } } };
            var clockTwo = new GameClock(32.0, 8);
            var pacingTwo = new PacingService(stateTwo, clockTwo, cfg);
            clockTwo.AdvanceTicks(13);
            Assert.AreEqual(0, pacingTwo.PostsInBurnoutWindow);

            var stateThree = new GameState
            {
                Posts =
                {
                    new ContentPiece { PostIndex = 0, PublishTickAbsolute = 5 },
                    new ContentPiece { PostIndex = 1, PublishTickAbsolute = 9 },
                },
            };
            var clockThree = new GameClock(32.0, 8);
            var pacingThree = new PacingService(stateThree, clockThree, cfg);
            clockThree.AdvanceTicks(12);
            Assert.AreEqual(2, pacingThree.PostsInBurnoutWindow);
        }

        [Test]
        public void Burnout_PermilleTableClamps()
        {
            DayCycleConfig cfg = DayCycleConfig.Default();

            Assert.AreEqual(1000, PermilleForKPosts(0, cfg));
            Assert.AreEqual(650, PermilleForKPosts(1, cfg));
            Assert.AreEqual(400, PermilleForKPosts(2, cfg));
            Assert.AreEqual(400, PermilleForKPosts(3, cfg));
            Assert.AreEqual(400, PermilleForKPosts(9, cfg));
        }

        /// <summary>Builds k posts all published at tick 0, checks NextPostScorePermille
        /// at tick 0 (all inside the window).</summary>
        private static int PermilleForKPosts(int k, DayCycleConfig cfg)
        {
            var state = new GameState();
            for (int i = 0; i < k; i++) state.Posts.Add(new ContentPiece { PostIndex = i, PublishTickAbsolute = 0 });
            var clock = new GameClock(32.0, 8);
            var pacing = new PacingService(state, clock, cfg);
            return pacing.NextPostScorePermille;
        }

        [Test]
        public void Burnout_ApplyExactValues()
        {
            Assert.AreEqual(16, PacingService.ApplyBurnout(24, 650, 3));
            Assert.AreEqual(13, PacingService.ApplyBurnout(20, 650, 3));
            Assert.AreEqual(8, PacingService.ApplyBurnout(12, 650, 3));
            Assert.AreEqual(18, PacingService.ApplyBurnout(27, 650, 3));
            Assert.AreEqual(10, PacingService.ApplyBurnout(24, 400, 3));
            Assert.AreEqual(8, PacingService.ApplyBurnout(20, 400, 3));

            // SPEC-content-scores.md §4.1 (authorized amendment #2): MinEffectiveScoreSum
            // 3 -> 5, so both the k=1 (650) and k=2 (400) rows for a raw sum of 5 now
            // clamp to 5, not 3.
            Assert.AreEqual(5, PacingService.ApplyBurnout(5, 650, 5));
            Assert.AreEqual(5, PacingService.ApplyBurnout(5, 400, 5));
        }

        // ---- Burnout applied to likes (test 7) ----

        [Test]
        public void Burnout_LikeTotals()
        {
            BalanceConfig cfg = BalanceConfig.Default();

            double r = LikeCurve.Reach(300, 1.0f, cfg);
            Assert.AreEqual(541.0511776651531, r, 1e-9);

            int s0 = PacingService.ApplyBurnout(20, 1000, 3);
            int s1 = PacingService.ApplyBurnout(20, 650, 3);
            int s2 = PacingService.ApplyBurnout(20, 400, 3);

            double m0 = LikeCurve.QualityMultiplier(s0, cfg);
            double m1 = LikeCurve.QualityMultiplier(s1, cfg);
            double m2 = LikeCurve.QualityMultiplier(s2, cfg);

            Assert.AreEqual(541, LikeCurve.ComputeTotal(m0, r, 1.0));
            Assert.AreEqual(291, LikeCurve.ComputeTotal(m1, r, 1.0));
            Assert.AreEqual(177, LikeCurve.ComputeTotal(m2, r, 1.0));
        }

        // ---- Facade opt-in + PublishPostInternal burnout wiring (tests 8-10) ----

        [Test]
        public void Publish_StampsBurnoutPermilleAndEffectiveSum()
        {
            var state = new GameState { Seed = 1, Followers = 100 };
            SimulationFacade facade = MakeFacade(state);

            ContentPiece first = facade.PublishPost("gaming");
            Assert.AreEqual(1000, first.BurnoutPermille);
            Assert.AreEqual(first.Creativity + first.Freshness + first.Visuals, first.ScoreSum);

            ContentPiece second = facade.PublishPost("gaming");
            Assert.AreEqual(650, second.BurnoutPermille);
            int rawSum = second.Creativity + second.Freshness + second.Visuals;
            Assert.AreEqual(PacingService.ApplyBurnout(rawSum, 650, 3), second.ScoreSum);
        }

        [Test]
        public void Burnout_ConsumesNoRng()
        {
            var stateWith = new GameState { Seed = 42, Followers = 100 };
            SimulationFacade facadeWith = MakeFacade(stateWith);
            facadeWith.PublishPost("gaming");
            ContentPiece secondWith = facadeWith.PublishPost("gaming");

            var stateWithout = new GameState { Seed = 42, Followers = 100 };
            var facadeWithout = new SimulationFacade(stateWithout, RetunedBalance(), Profile(), Topics(),
                EconomyConfig.Default(), null, null);
            facadeWithout.PublishPost("gaming");
            ContentPiece secondWithout = facadeWithout.PublishPost("gaming");

            Assert.AreEqual(secondWithout.Creativity, secondWith.Creativity);
            Assert.AreEqual(secondWithout.Freshness, secondWith.Freshness);
            Assert.AreEqual(secondWithout.Visuals, secondWith.Visuals);
            Assert.AreEqual(secondWithout.RngFactor, secondWith.RngFactor);

            // The burnout tax itself DOES differ (that's the point) -- with is 650, without is 1000.
            Assert.AreEqual(650, secondWith.BurnoutPermille);
            Assert.AreEqual(1000, secondWithout.BurnoutPermille);
        }

        [Test]
        public void Pacing_OptOut()
        {
            var state = new GameState { Seed = 1, Followers = 100 };
            var facade = new SimulationFacade(state, RetunedBalance(), Profile(), Topics(),
                EconomyConfig.Default(), null, null);

            Assert.IsNull(facade.Pacing);

            // Two back-to-back publishes; that's enough to prove burnout would have
            // kicked in (k would be 1) if Pacing existed.
            for (int i = 0; i < 2; i++)
            {
                ContentPiece piece = facade.PublishPost("gaming");
                Assert.AreEqual(1000, piece.BurnoutPermille);
                Assert.AreEqual(piece.Creativity + piece.Freshness + piece.Visuals, piece.ScoreSum);
            }
        }

        // ---- Catch-up: retuned tick rate stays tick-for-tick identical (tests 17-18) ----

        [Test]
        public void CatchUp_StillTickForTickIdentical()
        {
            BalanceConfig balCfg = RetunedBalance();
            Assert.AreEqual(4.0, balCfg.RealSecondsPerGameDay / balCfg.TicksPerGameDay, 1e-9);

            var stateA = new GameState { Seed = 1, Followers = 100 };
            var stateB = new GameState { Seed = 1, Followers = 100 };

            SimulationFacade facadeA = MakeFacade(stateA, balCfg);
            SimulationFacade facadeB = MakeFacade(stateB, balCfg);

            CatchUpSummary summary = facadeA.CatchUp(40_000); // 40 real s / 4.0 s-per-tick = 10 ticks
            for (int i = 0; i < 10; i++) facadeB.Advance(facadeB.Clock.RealSecondsPerTick);

            Assert.AreEqual(10, summary.TicksAdvanced);
            Assert.AreEqual(facadeB.Clock.TotalTicks, facadeA.Clock.TotalTicks);
            Assert.AreEqual(WriteEnvelope(stateB, balCfg), WriteEnvelope(stateA, balCfg));
        }

        [Test]
        public void CatchUp_CapUnchanged()
        {
            BalanceConfig balCfg = RetunedBalance();
            var state = new GameState { Seed = 1, Followers = 100 };
            SimulationFacade facade = MakeFacade(state, balCfg);

            CatchUpSummary summary = facade.CatchUp(1_000_000);

            Assert.AreEqual(64, summary.TicksAdvanced);
            Assert.IsTrue(summary.WasCapped);
            Assert.AreEqual(8, summary.DaysAdvanced);
        }

        // ---- Clock pause invariants (tests 19-20; already-shipped GameClock behaviour,
        // re-verified here as the pacing spec's own contract) ----

        [Test]
        public void PausedClock_DiscardsRealTime()
        {
            var clock = new GameClock(32.0, 8);
            clock.IsPaused = true;
            clock.Advance(600.0);
            Assert.AreEqual(0, clock.TotalTicks);

            clock.IsPaused = false;
            clock.Advance(0.0);
            Assert.AreEqual(0, clock.TotalTicks);
        }

        [Test]
        public void AdvanceTicks_WorksWhilePaused()
        {
            var clock = new GameClock(32.0, 8);
            clock.IsPaused = true;

            int tickedCount = 0;
            int dayAdvancedCount = 0;
            clock.Ticked += _ => tickedCount++;
            clock.DayAdvanced += _ => dayAdvancedCount++;

            clock.AdvanceTicks(3);

            Assert.AreEqual(3, clock.TotalTicks);
            Assert.AreEqual(3, tickedCount);
            Assert.AreEqual(0, dayAdvancedCount);
        }

        // ---- Rolling window defeats the midnight escape (test 21) ----

        [Test]
        public void Burnout_MidnightIsNotAnEscape()
        {
            DayCycleConfig cfg = DayCycleConfig.Default();
            var state = new GameState { Posts = { new ContentPiece { PostIndex = 0, PublishTickAbsolute = 5 } } };
            var clock = new GameClock(32.0, 8);
            var pacing = new PacingService(state, clock, cfg);

            clock.AdvanceTicks(8); // tick 8 = day 1, 00:00

            Assert.AreEqual(1, pacing.PostsInBurnoutWindow);
        }

        // ---- The binding day-rhythm ledger (test 22) — SPEC-economy-time.md §11.4:
        // rewritten from ThreeDayNarrative_Ledger. Subject is the day rhythm + burnout,
        // both of which survive energy's removal; only the energy column dies. Every
        // tick-advance amount and every cash/follower/burnout assertion is unchanged —
        // none of them were ever derived FROM energy, only narrated alongside it. ----

        [Test]
        public void DayRhythmLedger()
        {
            BalanceConfig balCfg = RetunedBalance();
            EconomyConfig ecoCfg = EconomyConfig.Default();
            DayCycleConfig dayCfg = DayCycleConfig.Default();

            const int rawScoreSum = 20; // stipulated: Creativity 5 + Freshness 10 + Visuals 5

            ContentPiece MakeStipulatedPost(int index, int publishTick, int permille)
            {
                int scoreSum = PacingService.ApplyBurnout(rawScoreSum, permille, dayCfg.MinEffectiveScoreSum);
                double m = LikeCurve.QualityMultiplier(scoreSum, balCfg);
                // Followers-at-publish for A/B/C per the ledger: 100, 105, 117.
                int followersAtPublish = index == 0 ? 100 : index == 1 ? 105 : 117;
                double r = LikeCurve.Reach(followersAtPublish, 1.0f, balCfg);
                double x = LikeCurve.RngFactor(0.5, balCfg); // stipulated u5 = 0.5
                int total = LikeCurve.ComputeTotal(m, r, x);

                int[] daily = LikeCurve.SplitDaily(total, balCfg.CurveWeightsPerMille);
                int[] ticks = LikeCurve.SplitTicks(daily, balCfg.TicksPerGameDay);

                return new ContentPiece
                {
                    PostIndex = index,
                    TopicId = "gaming",
                    Creativity = 5,
                    Freshness = 10,
                    Visuals = 5,
                    ScoreSum = scoreSum,
                    BurnoutPermille = permille,
                    RngFactor = x,
                    PublishTickAbsolute = publishTick,
                    TotalLikesTarget = total,
                    DailyLikes = daily,
                    TickLikes = ticks,
                };
            }

            ContentPiece postA = MakeStipulatedPost(0, 5, 1000);
            Assert.AreEqual(300, postA.TotalLikesTarget);

            ContentPiece postB = MakeStipulatedPost(1, 13, 1000);
            Assert.AreEqual(307, postB.TotalLikesTarget);

            ContentPiece postC = MakeStipulatedPost(2, 21, 1000);
            Assert.AreEqual(325, postC.TotalLikesTarget);

            var state = new GameState
            {
                Seed = 12345,
                Followers = 100,
                Cash = 60,
                ClockTotalTicks = 2,
                Posts = { postA, postB, postC },
            };

            SimulationFacade facade = MakeFacade(state, balCfg, dayCfg);

            // 0:00 D0 06:00 tick2 -- wake, tap [+]. (followers 100, cash 60 -- given.)

            // 0:10/0:20/0:30 -- Concept/Production/Polish commits -> tick5, publish A.
            facade.Clock.AdvanceTicks(3);
            Assert.AreEqual(5, facade.Clock.TotalTicks);

            // Evening: ticks 6,7.
            facade.Clock.AdvanceTicks(2);

            // Sleep 3 ticks -> D1 06:00 (tick10).
            facade.Clock.AdvanceTicks(3);
            Assert.AreEqual(10, facade.Clock.TotalTicks);
            Assert.AreEqual(2, GameTime.TickOfDay(facade.Clock.TotalTicks, 8));

            // 3 commits -> tick13: A's day 1 closes (cash +3, followers +5), then publish B.
            facade.Clock.AdvanceTicks(3);
            Assert.AreEqual(13, facade.Clock.TotalTicks);
            Assert.AreEqual(63, state.Cash);
            Assert.AreEqual(105, state.Followers);

            // Evening + sleep -> D2 06:00 (tick18).
            facade.Clock.AdvanceTicks(5);
            Assert.AreEqual(18, facade.Clock.TotalTicks);
            Assert.AreEqual(2, GameTime.TickOfDay(facade.Clock.TotalTicks, 8));

            // 3 commits -> tick21: A's day 2 THEN B's day 1 close, then publish C.
            facade.Clock.AdvanceTicks(3);
            Assert.AreEqual(21, facade.Clock.TotalTicks);
            Assert.AreEqual(71, state.Cash);       // 63 + 5 (A day2) + 3 (B day1)
            Assert.AreEqual(117, state.Followers);  // 105 + 7 (A day2) + 5 (B day1)

            // Evening (2 ticks) then worked through the night (3 ticks) -> tick26.
            facade.Clock.AdvanceTicks(2);
            facade.Clock.AdvanceTicks(3);
            Assert.AreEqual(26, facade.Clock.TotalTicks);

            // The burnout post: k counts ONLY already-published posts (A@5, B@13, C@21) --
            // only C (26-21=5<8) is inside the rolling window.
            Assert.AreEqual(1, facade.Pacing.PostsInBurnoutWindow);
            Assert.AreEqual(650, facade.Pacing.NextPostScorePermille);

            int scoreSumD = PacingService.ApplyBurnout(rawScoreSum, facade.Pacing.NextPostScorePermille, dayCfg.MinEffectiveScoreSum);
            Assert.AreEqual(13, scoreSumD);
            double mD = LikeCurve.QualityMultiplier(scoreSumD, balCfg);
            double rD = LikeCurve.Reach(state.Followers, 1.0f, balCfg); // still 117 -- no boundary since tick21
            double xD = LikeCurve.RngFactor(0.5, balCfg);
            int totalD = LikeCurve.ComputeTotal(mD, rD, xD);
            Assert.AreEqual(175, totalD); // vs 325 fresh

            // Rests to the next wake tick (8 ticks away) -- a narrative choice, not an
            // energy-forced one now.
            Assert.AreEqual(8, GameTime.TicksUntilTickOfDay(26, 8, dayCfg.WakeTickOfDay));
            facade.Clock.AdvanceTicks(8);

            Assert.AreEqual(34, facade.Clock.TotalTicks);
            Assert.AreEqual(2, GameTime.TickOfDay(facade.Clock.TotalTicks, 8));
        }
    }
}
