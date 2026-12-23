namespace Game.Core
{
    /// <summary>
    /// Point-in-time diffable snapshot of everything OfflineCatchUp reports on.
    /// Diffing two snapshots — rather than counting events as they fire — is what
    /// makes OfflineCatchUp.Apply a pure function of (state, elapsedMs): it works
    /// identically whether or not anything is subscribed.
    /// </summary>
    public readonly struct SimSnapshot
    {
        public readonly int Followers;
        public readonly long Cash;
        public readonly long TotalLikes;
        public readonly int CompletedPosts;

        public SimSnapshot(int followers, long cash, long totalLikes, int completedPosts)
        {
            Followers = followers;
            Cash = cash;
            TotalLikes = totalLikes;
            CompletedPosts = completedPosts;
        }

        /// <summary>SPEC-economy-time.md §3.1: Capture(GameState) — one argument, the
        /// EnergyService parameter is gone (energy no longer exists to snapshot).</summary>
        public static SimSnapshot Capture(GameState state)
        {
            long totalLikes = 0;
            int completed = 0;
            foreach (ContentPiece p in state.Posts)
            {
                totalLikes += p.LikesSoFar;
                if (p.IsComplete) completed++;
            }

            return new SimSnapshot(state.Followers, state.Cash, totalLikes, completed);
        }
    }
}
