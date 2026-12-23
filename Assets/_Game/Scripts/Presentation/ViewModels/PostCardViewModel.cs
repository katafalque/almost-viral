using System;
using UnityEngine;

namespace Game.Presentation.ViewModels
{
    /// <summary>
    /// Bound by a pooled feed row. Populated once from the ContentPiece at
    /// PostPublished and then updated in place by LikesTicked/PostDayAdvanced/
    /// PostCompleted so the pooled PostCardView never needs to be recreated.
    /// </summary>
    public sealed class PostCardViewModel
    {
        public int PostIndex { get; }
        public string TopicName { get; }
        public Sprite TopicIcon { get; }
        public Color AccentColor { get; }
        public int Creativity { get; }
        public int Freshness { get; }
        public int Visuals { get; }

        /// <summary>SPEC-trends.md §5.3: locked at publish, never re-evaluated. Set once
        /// (trailing optional ctor params so existing call sites compile unchanged) —
        /// persists after completion, no event subscription needed.</summary>
        public bool WasOnTrend { get; }
        public int TrendBonusLikes { get; }

        /// <summary>SPEC-events.md §8.5: locked at publish, never re-evaluated. Set once
        /// (trailing optional ctor param, the WasOnTrend precedent). 0 == no boost.</summary>
        public int BoostBonusPercent { get; }

        /// <summary>SPEC-content-mastery.md §4.3: locked at publish, never re-evaluated.
        /// Set once (trailing optional ctor params, the WasOnTrend/BoostBonusPercent
        /// precedent).</summary>
        public bool WasHyped { get; }
        public int HypeBonusLikes { get; }

        public int LikesSoFar { get; private set; }
        public int DayIndex { get; private set; }
        public float Progress { get; private set; }
        public bool IsComplete { get; private set; }
        public long CashEarned { get; private set; }

        /// <summary>Likes gained on this single tick — drives heart-burst juice.</summary>
        public event Action<int> LikesTicked;
        public event Action LikesSoFarChanged;
        public event Action DayAdvanced;
        public event Action Completed;
        public event Action CashEarnedChanged;

        public PostCardViewModel(int postIndex, string topicName, Sprite topicIcon, Color accentColor,
            int creativity, int freshness, int visuals, bool wasOnTrend = false, int trendBonusLikes = 0, int boostBonusPercent = 0,
            bool wasHyped = false, int hypeBonusLikes = 0)
        {
            PostIndex = postIndex;
            TopicName = topicName;
            TopicIcon = topicIcon;
            AccentColor = accentColor;
            Creativity = creativity;
            Freshness = freshness;
            Visuals = visuals;
            WasOnTrend = wasOnTrend;
            TrendBonusLikes = trendBonusLikes;
            BoostBonusPercent = boostBonusPercent;
            WasHyped = wasHyped;
            HypeBonusLikes = hypeBonusLikes;
        }

        public void ApplyLikesTick(int likesThisTick, int totalLikesSoFar)
        {
            LikesSoFar = totalLikesSoFar;
            LikesTicked?.Invoke(likesThisTick);
            LikesSoFarChanged?.Invoke();
        }

        public void ApplyDayAdvanced(int postDay)
        {
            DayIndex = postDay;
            Progress = postDay / 14f;
            DayAdvanced?.Invoke();
        }

        public void ApplyCompleted()
        {
            IsComplete = true;
            Completed?.Invoke();
        }

        /// <summary>Fed by SimulationFacade.PostCashEarned so a card can show "earned $18".</summary>
        public void ApplyCashEarned(long postTotalCash)
        {
            CashEarned = postTotalCash;
            CashEarnedChanged?.Invoke();
        }
    }
}
