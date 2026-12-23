using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-money-gear.md §9 tests 10-14.
    public class GearServiceTests
    {
        private static (GameState state, Wallet wallet, GearService service) MakeRig(long startingCash)
        {
            var state = new GameState { Cash = startingCash };
            var wallet = new Wallet(state);
            var service = new GearService(state, GearEffectTests.BuildCatalog(), wallet);
            return (state, wallet, service);
        }

        // Spec test 10: successful purchase deducts cash, adds the id, and raises events
        // in the pinned order: CashChanged, GearPurchased, ModifiersChanged.
        [Test]
        public void TryPurchase_Success_DeductsCash_AddsId_RaisesEventsInOrder()
        {
            (GameState state, Wallet wallet, GearService service) = MakeRig(200);
            var order = new List<string>();
            wallet.CashChanged += (_, _) => order.Add("CashChanged");
            service.GearPurchased += _ => order.Add("GearPurchased");
            service.ModifiersChanged += _ => order.Add("ModifiersChanged");

            PurchaseResult result = service.TryPurchase("ringlight_t1");

            Assert.AreEqual(PurchaseResult.Success, result);
            Assert.AreEqual(80, wallet.Cash);
            CollectionAssert.AreEqual(new[] { "ringlight_t1" }, service.OwnedIds);
            CollectionAssert.AreEqual(new[] { "CashChanged", "GearPurchased", "ModifiersChanged" }, order);
        }

        // Spec test 11: insufficient funds changes nothing, raises zero events.
        [Test]
        public void TryPurchase_InsufficientFunds_ChangesNothing()
        {
            (GameState state, Wallet wallet, GearService service) = MakeRig(119);
            var events = new List<string>();
            wallet.CashChanged += (_, _) => events.Add("CashChanged");
            service.GearPurchased += _ => events.Add("GearPurchased");
            service.ModifiersChanged += _ => events.Add("ModifiersChanged");

            PurchaseResult result = service.TryPurchase("ringlight_t1");

            Assert.AreEqual(PurchaseResult.InsufficientFunds, result);
            Assert.AreEqual(119, wallet.Cash);
            Assert.AreEqual(0, service.OwnedIds.Count);
            Assert.AreEqual(0, events.Count);
        }

        // Spec test 12: double-purchase is idempotent — second call is a no-op.
        [Test]
        public void TryPurchase_Duplicate_IsIdempotent()
        {
            (GameState state, Wallet wallet, GearService service) = MakeRig(500);
            int purchasedCount = 0;
            service.GearPurchased += _ => purchasedCount++;

            PurchaseResult first = service.TryPurchase("ringlight_t1");
            long cashAfterFirst = wallet.Cash;
            PurchaseResult second = service.TryPurchase("ringlight_t1");

            Assert.AreEqual(PurchaseResult.Success, first);
            Assert.AreEqual(PurchaseResult.AlreadyOwned, second);
            Assert.AreEqual(cashAfterFirst, wallet.Cash);
            Assert.AreEqual(1, service.OwnedIds.Count);
            Assert.AreEqual(1, purchasedCount);
        }

        // Spec test 13: tier 2 without tier 1 is rejected.
        [Test]
        public void TryPurchase_Tier2WithoutTier1_IsRejected()
        {
            (GameState state, Wallet wallet, GearService service) = MakeRig(5000);

            PurchaseResult result = service.TryPurchase("ringlight_t2");

            Assert.AreEqual(PurchaseResult.PrerequisiteMissing, result);
            Assert.AreEqual(5000, wallet.Cash);
        }

        // Spec test 14: unknown id is rejected, no mutation.
        [Test]
        public void TryPurchase_UnknownId_IsRejected()
        {
            (GameState state, Wallet wallet, GearService service) = MakeRig(5000);

            PurchaseResult result = service.TryPurchase("laser_t9");

            Assert.AreEqual(PurchaseResult.UnknownGear, result);
            Assert.AreEqual(5000, wallet.Cash);
            Assert.AreEqual(0, service.OwnedIds.Count);
        }
    }
}
