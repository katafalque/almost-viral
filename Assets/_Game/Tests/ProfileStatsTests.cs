using System.Collections.Generic;
using Game.Core;
using Game.Presentation.Simulation;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-ui-layout-v2.md §10.1 ProfileStatsTests.
    public class ProfileStatsTests
    {
        private static List<ContentPiece> Fixture()
        {
            return new List<ContentPiece>
            {
                new ContentPiece { PostIndex = 0, LikesSoFar = 12400, DaysCompleted = 3 },
                new ContentPiece { PostIndex = 1, LikesSoFar = 8100, DaysCompleted = 14 },
                new ContentPiece { PostIndex = 2, LikesSoFar = 300, DaysCompleted = 14 },
                new ContentPiece { PostIndex = 3, LikesSoFar = 1200, DaysCompleted = 14 },
            };
        }

        [Test]
        public void TotalLikes_SumsAllPosts()
        {
            Assert.AreEqual(22000L, ProfileStats.TotalLikes(Fixture()));
        }

        [Test]
        public void PostsPublished_CountsAllPosts()
        {
            Assert.AreEqual(4, ProfileStats.PostsPublished(Fixture()));
        }

        [Test]
        public void PostsLive_CountsIncompleteOnly()
        {
            Assert.AreEqual(1, ProfileStats.PostsLive(Fixture()));
        }

        [Test]
        public void EmptyList_ReturnsZeros()
        {
            var empty = new List<ContentPiece>();
            Assert.AreEqual(0L, ProfileStats.TotalLikes(empty));
            Assert.AreEqual(0, ProfileStats.PostsPublished(empty));
            Assert.AreEqual(0, ProfileStats.PostsLive(empty));
        }

        [Test]
        public void TotalLikes_AccumulatesAsLong_NoIntOverflow()
        {
            var posts = new List<ContentPiece>
            {
                new ContentPiece { PostIndex = 0, LikesSoFar = int.MaxValue, DaysCompleted = 14 },
                new ContentPiece { PostIndex = 1, LikesSoFar = int.MaxValue, DaysCompleted = 14 },
            };
            Assert.AreEqual(4294967294L, ProfileStats.TotalLikes(posts));
        }
    }
}
