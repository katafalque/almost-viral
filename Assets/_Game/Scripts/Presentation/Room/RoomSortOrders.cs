namespace Game.Presentation.Room
{
    /// <summary>
    /// Canonical room-v2 sort layers (SPEC-room-v2.md §5). Depth rule: an object's
    /// depth is its base row (anchor y) — larger base y paints later; the rug is the
    /// one exception (flat decal, forced behind every physical object). Paint order IS
    /// child order in the diorama element; these constants are the single authored
    /// source both the authored <c>PropSlotSO</c> assets and the §9.1 ordering tests
    /// pin against. Tie rulings F1 (ringlight behind the walking character) and the
    /// desk-in-front-of-standing-character ruling are encoded here.
    /// </summary>
    public static class RoomSortOrders
    {
        public const int Shell = 0;
        public const int Garland = 5;
        public const int WallFrames = 8;
        public const int Plaques = 10;
        public const int Rug = 15;
        public const int Bed = 20;
        public const int CharSleeping = 21;
        public const int BedFront = 22;
        public const int Chair = 30;
        public const int Shelf = 32;
        public const int CharSitting = 45;
        public const int Plant = 47;
        public const int PhoneT2Floor = 48;
        public const int Ringlight = 49;
        public const int CharStanding = 50;
        public const int Desk = 55;
        public const int Pc = 60;
        public const int PhoneT1Desk = 61;
        public const int Mic = 62;
        public const int Fx = 70;
    }
}
