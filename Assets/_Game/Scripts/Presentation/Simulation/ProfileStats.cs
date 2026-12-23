using System.Collections.Generic;
using Game.Core;

namespace Game.Presentation.Simulation
{
    /// <summary>
    /// SPEC-ui-layout-v2.md §9: pure static Profile-tab aggregates over
    /// <see cref="ContentPiece"/> — computed in Presentation (no Game.Core change).
    /// <see cref="ProfileViewModel"/> is the only caller.
    /// </summary>
    public static class ProfileStats
    {
        /// <summary>Accumulates into a <c>long</c> — int overflow at ~2.1B likes is
        /// reachable late-game.</summary>
        public static long TotalLikes(IReadOnlyList<ContentPiece> posts)
        {
            long total = 0L;
            for (int i = 0; i < posts.Count; i++)
            {
                total += posts[i].LikesSoFar;
            }
            return total;
        }

        public static int PostsPublished(IReadOnlyList<ContentPiece> posts) => posts.Count;

        public static int PostsLive(IReadOnlyList<ContentPiece> posts)
        {
            int count = 0;
            for (int i = 0; i < posts.Count; i++)
            {
                if (!posts[i].IsComplete) count++;
            }
            return count;
        }
    }
}
