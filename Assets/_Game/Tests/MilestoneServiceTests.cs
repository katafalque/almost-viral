using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-milestones.md §9 tests 1-10, 25. Shared fixture: the four §1 milestones.
    // Wallet starts at $60 unless stated.
    public class MilestoneServiceTests
    {
        private static MilestoneCatalog Fixture()
        {
            return new MilestoneCatalog(new[]
            {
                new MilestoneDef("ms_1k", 1_000, "Rising Star", "1,000 FOLLOWERS", "", 250),
                new MilestoneDef("ms_10k", 10_000, "Trend Setter", "10,000 FOLLOWERS", "", 2_500),
                new MilestoneDef("ms_100k", 100_000, "Main Character", "100,000 FOLLOWERS", "", 25_000),
                new MilestoneDef("ms_1m", 1_000_000, "Actually Viral", "1,000,000 FOLLOWERS", "", 250_000),
            });
        }

        private static (GameState state, Wallet wallet, MilestoneService svc) Make(int followers = 0, long cash = 60)
        {
            var state = new GameState { Followers = followers, Cash = cash };
            var wallet = new Wallet(state);
            var svc = new MilestoneService(state, Fixture(), wallet);
            return (state, wallet, svc);
        }

        // Test 1: Evaluate_BelowThreshold_ClaimsNothing.
        [Test]
        public void Evaluate_BelowThreshold_ClaimsNothing()
        {
            var (state, wallet, svc) = Make();

            int claimed = svc.Evaluate(999);

            Assert.AreEqual(0, claimed);
            Assert.AreEqual(0, svc.ClaimedIds.Count);
            Assert.AreEqual(60, wallet.Cash);
            Assert.IsNull(svc.Pending);
        }

        // Test 2: Evaluate_ExactThreshold_ClaimsAndCredits (W1).
        [Test]
        public void Evaluate_ExactThreshold_ClaimsAndCredits()
        {
            var (state, wallet, svc) = Make();
            var claims = new List<(MilestoneDef def, long cash)>();
            svc.MilestoneClaimed += (d, c) => claims.Add((d, c));

            state.Followers = 1_000;
            int claimed = svc.Evaluate(1000);

            Assert.AreEqual(1, claimed);
            CollectionAssert.AreEqual(new[] { "ms_1k" }, svc.ClaimedIds);
            Assert.AreEqual(310, wallet.Cash);
            Assert.AreEqual("ms_1k", svc.Pending.Id);
            Assert.AreEqual(1, claims.Count);
            Assert.AreEqual("ms_1k", claims[0].def.Id);
            Assert.AreEqual(250, claims[0].cash);
        }

        // Test 3: Evaluate_Repeated_IsIdempotent (W2).
        [Test]
        public void Evaluate_Repeated_IsIdempotent()
        {
            var (state, wallet, svc) = Make();
            int events = 0;
            svc.MilestoneClaimed += (d, c) => events++;

            Assert.AreEqual(1, svc.Evaluate(1000));
            Assert.AreEqual(0, svc.Evaluate(1000));
            Assert.AreEqual(0, svc.Evaluate(1000));

            Assert.AreEqual(310, wallet.Cash);
            Assert.AreEqual(1, svc.ClaimedIds.Count);
            Assert.AreEqual(1, events);
        }

        // Test 4: Evaluate_MultiCross_ClaimsAllCreditsAll_PendingIsHighest (W3).
        [Test]
        public void Evaluate_MultiCross_ClaimsAllCreditsAll_PendingIsHighest()
        {
            var (state, wallet, svc) = Make();
            var order = new List<string>();
            svc.MilestoneClaimed += (d, c) => order.Add(d.Id);

            int claimed = svc.Evaluate(100_000);

            Assert.AreEqual(3, claimed);
            CollectionAssert.AreEqual(new[] { "ms_1k", "ms_10k", "ms_100k" }, svc.ClaimedIds);
            Assert.AreEqual(27_810, wallet.Cash);
            CollectionAssert.AreEqual(new[] { "ms_1k", "ms_10k", "ms_100k" }, order);
            Assert.AreEqual("ms_100k", svc.Pending.Id);
        }

        // Test 5: Evaluate_FollowersDrop_DoesNotUnclaimOrRefire (W4).
        [Test]
        public void Evaluate_FollowersDrop_DoesNotUnclaimOrRefire()
        {
            var (state, wallet, svc) = Make();
            svc.Evaluate(1000); // W1 baseline: cash 310, claimed ms_1k

            int claimed1 = svc.Evaluate(500);
            Assert.AreEqual(0, claimed1);
            Assert.AreEqual(310, wallet.Cash);
            Assert.AreEqual("Rising Star", svc.CurrentTitle);

            int claimed2 = svc.Evaluate(1_200);
            Assert.AreEqual(0, claimed2);
            Assert.AreEqual(310, wallet.Cash);
        }

        // Test 6: Ctor_Reconciles_SilentlyBackClaims (W5).
        [Test]
        public void Ctor_Reconciles_SilentlyBackClaims()
        {
            var state = new GameState { Followers = 40_000, Cash = 5_000 };
            var wallet = new Wallet(state);
            int events = 0;

            var svc = new MilestoneService(state, Fixture(), wallet);
            svc.MilestoneClaimed += (d, c) => events++;

            CollectionAssert.AreEqual(new[] { "ms_1k", "ms_10k" }, svc.ClaimedIds);
            Assert.AreEqual(5_000, wallet.Cash);
            Assert.IsNull(svc.Pending);
            Assert.AreEqual(0, events);
            Assert.AreEqual("Trend Setter", svc.CurrentTitle);
        }

        // Test 7: Ctor_Reconciliation_IsIdempotentOnV4Save.
        [Test]
        public void Ctor_Reconciliation_IsIdempotentOnV4Save()
        {
            var state = new GameState { Followers = 1_200, Cash = 900, ClaimedMilestoneIds = new List<string> { "ms_1k" } };
            var wallet = new Wallet(state);

            var svc = new MilestoneService(state, Fixture(), wallet);

            CollectionAssert.AreEqual(new[] { "ms_1k" }, svc.ClaimedIds);
            Assert.AreEqual(900, wallet.Cash);
        }

        // Test 8: CurrentTitle_IsHighestClaimed.
        [Test]
        public void CurrentTitle_IsHighestClaimed()
        {
            var state = new GameState();
            var wallet = new Wallet(state);
            var svc = new MilestoneService(state, Fixture(), wallet);
            Assert.AreEqual("", svc.CurrentTitle);

            state.ClaimedMilestoneIds.Add("ms_1k");
            Assert.AreEqual("Rising Star", svc.CurrentTitle);

            state.ClaimedMilestoneIds.Add("ms_10k");
            Assert.AreEqual("Trend Setter", svc.CurrentTitle);
        }

        // Test 9: Pending_UnknownId_ReturnsNullWithoutThrowing.
        [Test]
        public void Pending_UnknownId_ReturnsNullWithoutThrowing()
        {
            var state = new GameState { PendingMilestoneId = "ms_ghost" };
            var wallet = new Wallet(state);
            var svc = new MilestoneService(state, Fixture(), wallet);

            Assert.IsNull(svc.Pending);
            Assert.IsTrue(svc.HasPending);

            svc.ClearPending();
            Assert.AreEqual("", state.PendingMilestoneId);
        }

        // Test 10: ClearPending_LeavesClaimsAndCashIntact.
        [Test]
        public void ClearPending_LeavesClaimsAndCashIntact()
        {
            var (state, wallet, svc) = Make();
            svc.Evaluate(1000); // W1 baseline

            svc.ClearPending();

            Assert.IsFalse(svc.HasPending);
            Assert.AreEqual(1, svc.ClaimedIds.Count);
            Assert.AreEqual(310, wallet.Cash);
        }

        // Test 25: ZeroCode_NewMilestoneFromCatalogAlone. No production code
        // references "ms_test_500" by id anywhere — the catalog is the only registry.
        [Test]
        public void ZeroCode_NewMilestoneFromCatalogAlone()
        {
            var defs = new List<MilestoneDef>
            {
                new MilestoneDef("ms_1k", 1_000, "Rising Star", "1,000 FOLLOWERS", "", 250),
                new MilestoneDef("ms_10k", 10_000, "Trend Setter", "10,000 FOLLOWERS", "", 2_500),
                new MilestoneDef("ms_100k", 100_000, "Main Character", "100,000 FOLLOWERS", "", 25_000),
                new MilestoneDef("ms_1m", 1_000_000, "Actually Viral", "1,000,000 FOLLOWERS", "", 250_000),
                new MilestoneDef("ms_test_500", 500, "Tester", "500 FOLLOWERS", "", 5),
            };
            var catalog = new MilestoneCatalog(defs);
            var state = new GameState { Followers = 400, Cash = 60 };
            var wallet = new Wallet(state);
            var svc = new MilestoneService(state, catalog, wallet);

            int claimed = svc.Evaluate(500);

            Assert.AreEqual(1, claimed);
            Assert.AreEqual(65, wallet.Cash);
            Assert.AreEqual("Tester", svc.CurrentTitle);
            Assert.AreEqual("ms_test_500", svc.Pending.Id);
        }
    }
}
