using Game.Presentation.Room;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-room-v2.md §9.1 RoomSortOrderTests (tests 26-27), over the canonical
    // RoomSortOrders constants.
    public class RoomSortOrderTests
    {
        [Test]
        public void DeskGroup_IsStrictlyOrdered()
        {
            // Seated: chair behind her back, desk over her lap, monitor+mic on the desk,
            // mic over pc (mic_t2 boom crosses a monitor corner) — §5 desk-group proof.
            Assert.Less(RoomSortOrders.Chair, RoomSortOrders.CharSitting);
            Assert.Less(RoomSortOrders.CharSitting, RoomSortOrders.Desk);
            Assert.Less(RoomSortOrders.Desk, RoomSortOrders.Pc);
            Assert.Less(RoomSortOrders.Pc, RoomSortOrders.PhoneT1Desk);
            Assert.Less(RoomSortOrders.PhoneT1Desk, RoomSortOrders.Mic);

            // Walking lane: floor gear behind the standing character (F1 ringlight
            // ruling), desk in front of her at the desk waypoint.
            Assert.Less(RoomSortOrders.PhoneT2Floor, RoomSortOrders.CharStanding);
            Assert.Less(RoomSortOrders.Ringlight, RoomSortOrders.CharStanding);
            Assert.Less(RoomSortOrders.CharStanding, RoomSortOrders.Desk);
        }

        [Test]
        public void Rug_IsBehindEveryPhysicalProp()
        {
            int rug = RoomSortOrders.Rug;
            Assert.Less(rug, RoomSortOrders.Bed);
            Assert.Less(rug, RoomSortOrders.Chair);
            Assert.Less(rug, RoomSortOrders.Shelf);
            Assert.Less(rug, RoomSortOrders.Plant);
            Assert.Less(rug, RoomSortOrders.PhoneT2Floor);
            Assert.Less(rug, RoomSortOrders.Ringlight);
            Assert.Less(rug, RoomSortOrders.Desk);
            Assert.Less(rug, RoomSortOrders.CharStanding);
            Assert.Less(rug, RoomSortOrders.CharSitting);
        }
    }
}
