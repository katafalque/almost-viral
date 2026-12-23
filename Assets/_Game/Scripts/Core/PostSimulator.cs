using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Subscribes to GameClock.Ticked and, on every tick, iterates active posts in
    /// ascending PublishTickAbsolute (ties broken by ascending PostIndex) — a fixed
    /// order, so concurrency between overlapping posts is deterministic.
    /// </summary>
    public sealed class PostSimulator
    {
        private readonly GameState _state;
        private readonly BalanceConfig _cfg;
        private readonly GameClock _clock;
        private readonly EconomyConfig _eco;
        private readonly Wallet _wallet;
        private readonly List<ContentPiece> _order = new List<ContentPiece>();

        public event Action<int, int, int> PostLikesTicked;   // postIndex, likesThisTick, postTotalLikes
        public event Action<int, int, int> PostDayAdvanced;   // postIndex, postDay(1..14), likesThatDay
        public event Action<int, int, int> PostCompleted;     // postIndex, totalLikes, totalFollowersGained
        public event Action<int, int> FollowersChanged;       // newTotal, delta
        public event Action<int, long, long> PostCashEarned;  // postIndex, cashThisDay, postTotalCash

        /// <summary>
        /// eco/wallet are optional — when either is null, no cash is credited (preserves
        /// every existing direct-construction test). SimulationFacade always supplies
        /// both. See SPEC-money-gear.md §6.
        /// </summary>
        public PostSimulator(GameState state, BalanceConfig cfg, GameClock clock, EconomyConfig eco = null, Wallet wallet = null)
        {
            _state = state;
            _cfg = cfg;
            _clock = clock;
            _eco = eco;
            _wallet = wallet;
            _clock.Ticked += OnTicked;
        }

        public void RegisterPost(ContentPiece piece)
        {
            _order.Add(piece);
            _order.Sort((a, b) =>
            {
                int c = a.PublishTickAbsolute.CompareTo(b.PublishTickAbsolute);
                return c != 0 ? c : a.PostIndex.CompareTo(b.PostIndex);
            });
        }

        private void OnTicked(int absoluteTick)
        {
            int lifetimeTicks = _cfg.PostLifetimeDays * _cfg.TicksPerGameDay;

            for (int i = 0; i < _order.Count; i++)
            {
                ContentPiece piece = _order[i];
                if (piece.IsComplete) continue;

                int age = absoluteTick - piece.PublishTickAbsolute; // 1-based after the publish tick
                if (age <= 0) continue;

                if (age > lifetimeTicks)
                {
                    piece.DaysCompleted = _cfg.PostLifetimeDays;
                    continue;
                }

                int likes = piece.TickLikes[age - 1];
                piece.LikesSoFar += likes;
                PostLikesTicked?.Invoke(piece.PostIndex, likes, piece.LikesSoFar);

                if (age % _cfg.TicksPerGameDay == 0)
                {
                    int d = age / _cfg.TicksPerGameDay - 1; // 0-based day just finished
                    piece.DaysCompleted = d + 1;

                    // Cash before followers (§2.3): priced by the audience at day start,
                    // independent of the follower carry below.
                    if (_eco != null && _wallet != null)
                    {
                        int pending = piece.PendingCashMicros;
                        long cashDay = EconomyMath.CreditDay(piece.DailyLikes[d], _state.Followers, ref pending, _eco);
                        piece.PendingCashMicros = pending;
                        piece.CashEarned += cashDay;
                        if (cashDay > 0) _wallet.Credit(cashDay);
                        PostCashEarned?.Invoke(piece.PostIndex, cashDay, piece.CashEarned);
                    }

                    FollowerConversion.ApplyDay(_state, piece, d, _cfg,
                        (newTotal, delta) => FollowersChanged?.Invoke(newTotal, delta));

                    PostDayAdvanced?.Invoke(piece.PostIndex, d + 1, piece.DailyLikes[d]);

                    if (piece.DaysCompleted == _cfg.PostLifetimeDays)
                    {
                        PostCompleted?.Invoke(piece.PostIndex, piece.LikesSoFar, piece.FollowersGained);
                    }
                }
            }
        }
    }
}
