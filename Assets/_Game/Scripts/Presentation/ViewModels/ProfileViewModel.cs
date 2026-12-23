using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.ViewModels
{
    /// <summary>SPEC-ui-layout-v2.md §9: Profile tab v1 — plain C# ViewModel built once
    /// per tab entry (the <c>BuildShopViewModel</c> precedent), no live subscriptions of
    /// its own (<see cref="Flow.ProfileFlowState"/>.Unbind is a no-op on this VM;
    /// <see cref="Views.ProfileScreenView"/> just re-binds on the next visit).
    ///
    /// SPEC-content-identity.md §6 / SPEC-content-mastery.md §8 (Phase 4 dispatch 2):
    /// gained the handle row (+ rename cooldown state) and the specialization/mastery/
    /// pivot block. Both are read-only snapshots like everything else here — the live
    /// bits (rename success, tier-up, pivot announce) all trigger a fresh
    /// BuildProfileViewModel + re-Bind rather than mutating this VM in place.</summary>
    public sealed class ProfileViewModel
    {
        /// <summary>Pre-formatted via NumberFormatter.FormatHudFollowers — exact below
        /// 1,000,000, compact at/above (mirrors the HUD's own follower counter).</summary>
        public string FollowersDisplay { get; }

        public long TotalLikes { get; }
        public int PostsPublished { get; }
        public int PostsLive { get; }

        /// <summary>"" renders as "Aspiring creator" (view-side fallback).</summary>
        public string Title { get; }

        public IReadOnlyList<ProfileMilestoneVM> Milestones { get; }

        /// <summary>SPEC-content-identity.md §6: raw handle (view applies
        /// UsernameRules.Display) + the rename-cooldown state for the edit row.</summary>
        public string Handle { get; }
        public bool CanRename { get; }
        public int DaysUntilRename { get; }

        /// <summary>SPEC-content-mastery.md §8: "" == no specialization yet (tier &lt;
        /// MinSpecializationTier) — the headline/badge row hides itself.</summary>
        public string SpecializationTopicId { get; }
        public string SpecializationDisplayName { get; }
        public string SpecializationTierName { get; }
        public Sprite SpecializationBadge { get; }

        public IReadOnlyList<ProfileMasteryRowVM> MasteryRows { get; }

        /// <summary>Pivot Announcement gate (SPEC-content-mastery.md §5): enabled only
        /// when SpecializationTier == 3 (view checks via MasteryRows/SpecializationTopicId)
        /// AND CanAnnouncePivot; IsPivotGraceActive swaps the caption to the
        /// "PIVOTING · n DAYS LEFT" copy.</summary>
        public bool HasMasteryData { get; }
        public bool CanAnnouncePivot { get; }
        public bool IsPivotGraceActive { get; }
        public int DaysUntilPivotAvailable { get; }
        public int PivotGraceDaysRemaining { get; }

        public ProfileViewModel(string followersDisplay, long totalLikes, int postsPublished,
            int postsLive, string title, IReadOnlyList<ProfileMilestoneVM> milestones,
            string handle, bool canRename, int daysUntilRename,
            string specializationTopicId, string specializationDisplayName, string specializationTierName, Sprite specializationBadge,
            IReadOnlyList<ProfileMasteryRowVM> masteryRows,
            bool hasMasteryData, bool canAnnouncePivot, bool isPivotGraceActive, int daysUntilPivotAvailable, int pivotGraceDaysRemaining)
        {
            FollowersDisplay = followersDisplay;
            TotalLikes = totalLikes;
            PostsPublished = postsPublished;
            PostsLive = postsLive;
            Title = title;
            Milestones = milestones;

            Handle = handle;
            CanRename = canRename;
            DaysUntilRename = daysUntilRename;

            SpecializationTopicId = specializationTopicId;
            SpecializationDisplayName = specializationDisplayName;
            SpecializationTierName = specializationTierName;
            SpecializationBadge = specializationBadge;

            MasteryRows = masteryRows;

            HasMasteryData = hasMasteryData;
            CanAnnouncePivot = canAnnouncePivot;
            IsPivotGraceActive = isPivotGraceActive;
            DaysUntilPivotAvailable = daysUntilPivotAvailable;
            PivotGraceDaysRemaining = pivotGraceDaysRemaining;
        }
    }

    /// <summary>One milestone tile — icon = CardIcon ?? DecorSprite (same fallback as
    /// UIRootController.BuildMilestoneVm).</summary>
    public sealed class ProfileMilestoneVM
    {
        public string Id { get; }
        public string DisplayName { get; }
        public Sprite Icon { get; }
        public bool Claimed { get; }

        public ProfileMilestoneVM(string id, string displayName, Sprite icon, bool claimed)
        {
            Id = id;
            DisplayName = displayName;
            Icon = icon;
            Claimed = claimed;
        }
    }

    /// <summary>One row in the Profile mastery list (SPEC-content-mastery.md §8),
    /// pre-sorted tier desc then XP desc by UIRootController.BuildProfileViewModel.</summary>
    public sealed class ProfileMasteryRowVM
    {
        public string TopicId { get; }
        public string DisplayName { get; }
        public Sprite Icon { get; }
        public int Tier { get; }
        public string TierName { get; }

        /// <summary>0 at Expert (already-maxed rows show no "to next" caption).</summary>
        public int XpToNextTier { get; }

        public ProfileMasteryRowVM(string topicId, string displayName, Sprite icon, int tier, string tierName, int xpToNextTier)
        {
            TopicId = topicId;
            DisplayName = displayName;
            Icon = icon;
            Tier = tier;
            TierName = tierName;
            XpToNextTier = xpToNextTier;
        }
    }
}
