using System.Collections.Generic;
using Game.Presentation.Room;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-shop-room.md §8 test 12.
    public class RoomPropSelectionTests
    {
        private static readonly List<string> RinglightTiers = new List<string> { "prop_ringlight_t1", "prop_ringlight_t2" };
        private static readonly List<string> MicTiers = new List<string> { "prop_mic_t1", "prop_mic_t2" };

        [TestCase("prop_ringlight", 0, "prop_ringlight")]
        [TestCase("prop_ringlight", 1, "prop_ringlight_t1")]
        [TestCase("prop_ringlight", 2, "prop_ringlight_t2")]
        [TestCase("prop_ringlight", 3, "prop_ringlight_t2")]
        public void SpriteIdForTier_RinglightWorkedValues_MatchSpec(string stockId, int ownedTier, string expected)
        {
            string result = RoomPropSelection.SpriteIdForTier(stockId, RinglightTiers, ownedTier);
            Assert.AreEqual(expected, result);
        }

        [TestCase(null, 0, null)]
        [TestCase(null, 1, "prop_mic_t1")]
        public void SpriteIdForTier_MicWorkedValues_MatchSpec(string stockId, int ownedTier, string expected)
        {
            string result = RoomPropSelection.SpriteIdForTier(stockId, MicTiers, ownedTier);
            Assert.AreEqual(expected, result);
        }
    }
}
