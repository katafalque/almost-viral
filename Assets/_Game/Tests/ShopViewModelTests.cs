using System.Collections.Generic;
using Game.Core;
using Game.Presentation.ViewModels;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-shop-room.md §8 tests 1-11.
    public class ShopViewModelTests
    {
        private static List<ShopLineSource> BuildSources()
        {
            return new List<ShopLineSource>
            {
                new ShopLineSource
                {
                    LineId = "ringlight", DisplayName = "Ring Light",
                    Items = new List<ShopItemSource>
                    {
                        new ShopItemSource { GearId = "ringlight_t1", Tier = 1, DisplayName = "Clip-On Ring Light", Cost = 120, Axis = ScoreAxis.Visuals, BaselineBonus = 0.3f, VarianceDelta = -0.6f },
                        new ShopItemSource { GearId = "ringlight_t2", Tier = 2, DisplayName = "Studio Softbox Ring", Cost = 480, Axis = ScoreAxis.Visuals, BaselineBonus = 0.8f, VarianceDelta = -1.3f },
                    },
                },
                new ShopLineSource
                {
                    LineId = "mic", DisplayName = "Mic",
                    Items = new List<ShopItemSource>
                    {
                        new ShopItemSource { GearId = "mic_t1", Tier = 1, DisplayName = "USB Podcast Mic", Cost = 150, Axis = ScoreAxis.Creativity, BaselineBonus = 0.3f, VarianceDelta = -0.6f },
                        new ShopItemSource { GearId = "mic_t2", Tier = 2, DisplayName = "Shotgun Mic + Boom", Cost = 600, Axis = ScoreAxis.Creativity, BaselineBonus = 0.8f, VarianceDelta = -1.3f },
                    },
                },
                new ShopLineSource
                {
                    LineId = "phone", DisplayName = "Phone",
                    Items = new List<ShopItemSource>
                    {
                        new ShopItemSource { GearId = "phone_t1", Tier = 1, DisplayName = "Refurb Flagship", Cost = 180, Axis = ScoreAxis.Visuals, BaselineBonus = 0.7f, VarianceDelta = 0f },
                        new ShopItemSource { GearId = "phone_t2", Tier = 2, DisplayName = "Pocket Cinema Phone", Cost = 720, Axis = ScoreAxis.Visuals, BaselineBonus = 1.6f, VarianceDelta = 0f },
                    },
                },
                new ShopLineSource
                {
                    LineId = "pc", DisplayName = "PC / Editing",
                    Items = new List<ShopItemSource>
                    {
                        new ShopItemSource { GearId = "pc_t1", Tier = 1, DisplayName = "Budget Editing Laptop", Cost = 210, Axis = ScoreAxis.Creativity, BaselineBonus = 0.7f, VarianceDelta = 0f },
                        new ShopItemSource { GearId = "pc_t2", Tier = 2, DisplayName = "Render Beast PC", Cost = 840, Axis = ScoreAxis.Creativity, BaselineBonus = 1.6f, VarianceDelta = 0f },
                    },
                },
            };
        }

        private static (GameState state, Wallet wallet, GearService gear, ShopViewModel vm) MakeRig(long cash, IEnumerable<string> ownedGearIds = null)
        {
            var state = new GameState { Cash = cash };
            if (ownedGearIds != null) state.OwnedGearIds.AddRange(ownedGearIds);
            var wallet = new Wallet(state);
            var gear = new GearService(state, GearEffectTests.BuildCatalog(), wallet);
            var vm = new ShopViewModel(BuildSources(), gear, wallet);
            return (state, wallet, gear, vm);
        }

        private static ShopRowVM FindRow(ShopViewModel vm, string gearId)
        {
            foreach (ShopLineVM line in vm.Lines)
                foreach (ShopRowVM row in line.Rows)
                    if (row.GearId == gearId) return row;
            return null;
        }

        // Test 1.
        [TestCase(true, 1, 1, 120, 0, ShopRowState.Owned)]
        [TestCase(false, 0, 1, 120, 120, ShopRowState.Affordable)]
        [TestCase(false, 0, 1, 120, 119, ShopRowState.Insufficient)]
        [TestCase(false, 0, 2, 480, 99999, ShopRowState.Locked)]
        [TestCase(false, 1, 2, 480, 480, ShopRowState.Affordable)]
        public void ResolveState_WorkedValues_MatchSpec(bool owned, int ownedTierInLine, int tier, long cost, long cash, ShopRowState expected)
        {
            Assert.AreEqual(expected, ShopViewModel.ResolveState(owned, ownedTierInLine, tier, cost, cash));
        }

        // Test 2.
        [TestCase(ScoreAxis.Visuals, 0.3f, -0.6f, "+0.3 Visuals, steadier scores")]
        [TestCase(ScoreAxis.Visuals, 0.7f, 0f, "+0.7 Visuals")]
        [TestCase(ScoreAxis.Creativity, 0.8f, -1.3f, "+0.8 Creativity, steadier scores")]
        [TestCase(ScoreAxis.Creativity, 1.6f, 0f, "+1.6 Creativity")]
        public void DescribeEffect_WorkedValues_MatchSpec(ScoreAxis axis, float baselineBonus, float varianceDelta, string expected)
        {
            Assert.AreEqual(expected, ShopViewModel.DescribeEffect(axis, baselineBonus, varianceDelta));
        }

        // Test 3.
        [Test]
        public void Rows_AreOrderedByCatalogLineThenAscendingTier()
        {
            (_, _, _, ShopViewModel vm) = MakeRig(0);

            Assert.AreEqual(4, vm.Lines.Count);
            string[] expectedLineOrder = { "ringlight", "mic", "phone", "pc" };
            for (int i = 0; i < expectedLineOrder.Length; i++)
            {
                Assert.AreEqual(expectedLineOrder[i], vm.Lines[i].LineId);
                Assert.AreEqual(2, vm.Lines[i].Rows.Count);
                Assert.AreEqual(1, vm.Lines[i].Rows[0].Tier);
                Assert.AreEqual(2, vm.Lines[i].Rows[1].Tier);
            }

            Assert.AreEqual("ringlight_t1", vm.Lines[0].Rows[0].GearId);
            Assert.AreEqual("pc_t2", vm.Lines[3].Rows[1].GearId);
        }

        // Test 4.
        [Test]
        public void Row_PriceFormatted_UsesDollarAndDigitGrouping()
        {
            (_, _, _, ShopViewModel vm) = MakeRig(0);

            Assert.AreEqual("$120", FindRow(vm, "ringlight_t1").PriceFormatted);
            Assert.AreEqual("$840", FindRow(vm, "pc_t2").PriceFormatted);

            var synthetic = new ShopItemSource { GearId = "x", Tier = 1, DisplayName = "X", Cost = 1234, Axis = ScoreAxis.Visuals, BaselineBonus = 1f, VarianceDelta = 0f };
            var line = new ShopLineSource { LineId = "x", DisplayName = "X", Items = new List<ShopItemSource> { synthetic } };
            var state = new GameState { Cash = 0 };
            var wallet = new Wallet(state);
            var gear = new GearService(state, GearEffectTests.BuildCatalog(), wallet);
            var syntheticVm = new ShopViewModel(new List<ShopLineSource> { line }, gear, wallet);
            Assert.AreEqual("$1,234", syntheticVm.Lines[0].Rows[0].PriceFormatted);
        }

        // Test 5.
        [Test]
        public void Row_LockHint_NamesThePreviousTier()
        {
            (_, _, _, ShopViewModel vm) = MakeRig(0);

            Assert.AreEqual("Needs Clip-On Ring Light", FindRow(vm, "ringlight_t2").LockHint);
            Assert.AreEqual("", FindRow(vm, "ringlight_t1").LockHint);
        }

        // Test 6.
        [Test]
        public void Purchase_Success_MarksRowOwned_UnlocksTier2_AndNeverPublishesIntermediateInsufficient()
        {
            (_, _, _, ShopViewModel vm) = MakeRig(120);
            int statesChangedCount = 0;
            bool sawIntermediateInsufficient = false;
            vm.StatesChanged += () =>
            {
                statesChangedCount++;
                if (FindRow(vm, "ringlight_t1").State == ShopRowState.Insufficient) sawIntermediateInsufficient = true;
            };

            PurchaseResult result = vm.TryPurchase("ringlight_t1");

            Assert.AreEqual(PurchaseResult.Success, result);
            Assert.AreEqual(ShopRowState.Owned, FindRow(vm, "ringlight_t1").State);
            Assert.AreEqual(ShopRowState.Insufficient, FindRow(vm, "ringlight_t2").State);
            Assert.AreEqual(1, statesChangedCount);
            Assert.IsFalse(sawIntermediateInsufficient);
        }

        // Test 7.
        [Test]
        public void Purchase_InsufficientFunds_RaisesResult_AndLeavesEveryStateUnchanged()
        {
            (GameState state, Wallet wallet, _, ShopViewModel vm) = MakeRig(119);
            int statesChangedCount = 0;
            vm.StatesChanged += () => statesChangedCount++;
            (PurchaseResult result, string gearId) attempt = default;
            vm.PurchaseAttempted += (r, id) => attempt = (r, id);

            PurchaseResult result = vm.TryPurchase("ringlight_t1");

            Assert.AreEqual(PurchaseResult.InsufficientFunds, result);
            Assert.AreEqual((PurchaseResult.InsufficientFunds, "ringlight_t1"), attempt);
            Assert.AreEqual(119, wallet.Cash);
            Assert.AreEqual(0, statesChangedCount);
        }

        // Test 8.
        [Test]
        public void Purchase_Tier2WithoutTier1_RaisesPrerequisiteMissing()
        {
            (GameState state, Wallet wallet, _, ShopViewModel vm) = MakeRig(5000);
            int statesChangedCount = 0;
            vm.StatesChanged += () => statesChangedCount++;

            PurchaseResult result = vm.TryPurchase("ringlight_t2");

            Assert.AreEqual(PurchaseResult.PrerequisiteMissing, result);
            Assert.AreEqual(5000, wallet.Cash);
            Assert.AreEqual(0, statesChangedCount);
            Assert.AreEqual(ShopRowState.Locked, FindRow(vm, "ringlight_t2").State);
        }

        // Test 9.
        [Test]
        public void Purchase_AlreadyOwnedAndUnknownId_AreSurfacedAndInert()
        {
            (GameState state, Wallet wallet, GearService gear, ShopViewModel vm) = MakeRig(500);
            int purchasedCount = 0;
            gear.GearPurchased += _ => purchasedCount++;

            PurchaseResult first = vm.TryPurchase("ringlight_t1");
            long cashAfterFirst = wallet.Cash;
            PurchaseResult second = vm.TryPurchase("ringlight_t1");

            Assert.AreEqual(PurchaseResult.Success, first);
            Assert.AreEqual(PurchaseResult.AlreadyOwned, second);
            Assert.AreEqual(cashAfterFirst, wallet.Cash);
            Assert.AreEqual(1, purchasedCount);

            PurchaseResult unknown = vm.TryPurchase("laser_t9");
            Assert.AreEqual(PurchaseResult.UnknownGear, unknown);
            Assert.AreEqual(cashAfterFirst, wallet.Cash);
        }

        // Test 10.
        [Test]
        public void CashCreditedWhileShopOpen_FlipsInsufficientToAffordable_AndRaisesStatesChangedOnce()
        {
            (GameState state, Wallet wallet, _, ShopViewModel vm) = MakeRig(100);
            Assert.AreEqual(ShopRowState.Insufficient, FindRow(vm, "ringlight_t1").State);
            Assert.AreEqual(ShopRowState.Insufficient, FindRow(vm, "mic_t1").State);

            int statesChangedCount = 0;
            vm.StatesChanged += () => statesChangedCount++;

            wallet.Credit(50);

            Assert.AreEqual(ShopRowState.Affordable, FindRow(vm, "ringlight_t1").State);
            Assert.AreEqual(ShopRowState.Affordable, FindRow(vm, "mic_t1").State);
            Assert.AreEqual(ShopRowState.Insufficient, FindRow(vm, "phone_t1").State);
            Assert.AreEqual(ShopRowState.Insufficient, FindRow(vm, "pc_t1").State);
            Assert.AreEqual(1, statesChangedCount);

            wallet.Credit(1);
            Assert.AreEqual(1, statesChangedCount);
        }

        // Test 11.
        [Test]
        public void OwnedTiersFromLoadedState_RenderAsOwnedOnFirstBuild()
        {
            (_, _, _, ShopViewModel vm) = MakeRig(0, new[] { "mic_t1", "ringlight_t1", "ringlight_t2" });

            Assert.AreEqual(ShopRowState.Owned, FindRow(vm, "ringlight_t1").State);
            Assert.AreEqual(ShopRowState.Owned, FindRow(vm, "ringlight_t2").State);
            Assert.AreEqual(ShopRowState.Owned, FindRow(vm, "mic_t1").State);
            Assert.AreEqual(ShopRowState.Insufficient, FindRow(vm, "mic_t2").State);
            Assert.AreEqual(ShopRowState.Locked, FindRow(vm, "phone_t2").State);
            Assert.AreEqual(ShopRowState.Locked, FindRow(vm, "pc_t2").State);
        }
    }
}
