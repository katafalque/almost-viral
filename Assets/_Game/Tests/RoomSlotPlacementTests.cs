using Game.Presentation.Room;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-room-v2.md §9.1 RoomSlotPlacementTests (tests 21-25).
    public class RoomSlotPlacementTests
    {
        private static readonly TierPlacementData[] NoOverrides = System.Array.Empty<TierPlacementData>();

        // phone_slot: slot anchor (332, 468) sort 48 (t2 floor tripod), override
        // tier 1 -> (438, 377) sort 61 (desk tripod) — §4.5/F7.
        private static readonly TierPlacementData[] PhoneOverrides =
        {
            new TierPlacementData(1, 438f, 377f, 61),
        };

        [Test]
        public void Tier0_NoStock_Hidden()
        {
            // mic: no stock sprite, nothing owned -> hidden.
            SlotPlacement p = RoomSlotPlacement.Resolve(0, 2, false, 540f, 377f, 62, NoOverrides);
            Assert.IsFalse(p.Visible);
            Assert.AreEqual(-1, p.TierIndex);
        }

        [Test]
        public void Tier0_WithStock_VisibleStockIndexMinusOne()
        {
            // pc: stock laptop present -> visible at TierIndex -1 (stock).
            SlotPlacement p = RoomSlotPlacement.Resolve(0, 2, true, 483f, 377f, 60, NoOverrides);
            Assert.IsTrue(p.Visible);
            Assert.AreEqual(-1, p.TierIndex);
            Assert.AreEqual(483f, p.AnchorX, 1e-4f);
            Assert.AreEqual(377f, p.AnchorY, 1e-4f);
            Assert.AreEqual(60, p.SortOrder);
        }

        [Test]
        public void TierAboveMax_ClampsToLastTier()
        {
            SlotPlacement p = RoomSlotPlacement.Resolve(5, 2, false, 483f, 377f, 60, NoOverrides);
            Assert.IsTrue(p.Visible);
            Assert.AreEqual(1, p.TierIndex);
        }

        [Test]
        public void TierOverride_AppliesAnchorAndSort()
        {
            SlotPlacement t1 = RoomSlotPlacement.Resolve(1, 2, false, 332f, 468f, 48, PhoneOverrides);
            Assert.AreEqual(438f, t1.AnchorX, 1e-4f);
            Assert.AreEqual(377f, t1.AnchorY, 1e-4f);
            Assert.AreEqual(61, t1.SortOrder);

            SlotPlacement t2 = RoomSlotPlacement.Resolve(2, 2, false, 332f, 468f, 48, PhoneOverrides);
            Assert.AreEqual(332f, t2.AnchorX, 1e-4f);
            Assert.AreEqual(468f, t2.AnchorY, 1e-4f);
            Assert.AreEqual(48, t2.SortOrder);
        }

        [Test]
        public void NoOverride_UsesSlotAnchorAndSort()
        {
            // ringlight t2 -> the slot's own (390, 470) sort 49.
            SlotPlacement p = RoomSlotPlacement.Resolve(2, 2, false, 390f, 470f, 49, NoOverrides);
            Assert.AreEqual(390f, p.AnchorX, 1e-4f);
            Assert.AreEqual(470f, p.AnchorY, 1e-4f);
            Assert.AreEqual(49, p.SortOrder);
        }
    }
}
