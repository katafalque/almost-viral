using System.Collections.Generic;
using Game.Core.Economy;
using Game.Core.Mastery;

namespace Game.Core
{
    /// <summary>
    /// Save-ready POCO. No Dictionary, no Unity types, no interfaces — all fields
    /// public and concrete so JsonUtility/System.Text.Json can bolt on later.
    /// </summary>
    public sealed class GameState
    {
        /// <summary>SPEC-events.md §6.1: "no event yet" — disables the resolve-time
        /// cooldown, mirrors EnergyUnset so a fresh game and a pre-event v3 save behave
        /// identically.</summary>
        public const int EventTickNever = -1;
        public const int BoostPercentMin = -50;
        public const int BoostPercentMax = 100;

        /// <summary>Structural bound for SaveService (S16); the design cap is
        /// EventConfig.EventHistoryLength.</summary>
        public const int MaxRecentEventIds = 16;

        /// <summary>SPEC-content-creation.md §4.4: structural bound mirroring
        /// MaxRecentEventIds; the design cap is CreationConfig.CardHistoryLength (6).</summary>
        public const int MaxRecentCardIds = 8;

        /// <summary>SPEC-content-identity.md §3: the cosmetic default handle, and the
        /// sentinel meaning "the first-run set never started the rename cooldown".</summary>
        public const string DefaultUsername = "creator";
        public const int UsernameNeverChanged = -1;

        /// <summary>SPEC-content-mastery.md §5: "the Pivot Announcement was never used".
        /// Mirrors UsernameNeverChanged.</summary>
        public const int PivotNeverAnnounced = -1;

        public int SchemaVersion = 6;
        public int Seed;
        public int Followers;
        public long Cash;
        public int NextPostIndex;
        public int ClockTotalTicks;

        /// <summary>SPEC-events.md §6.1: "" == none. At most one unresolved event.</summary>
        public string PendingEventId = "";
        public int LastEventTick = EventTickNever;

        /// <summary>0 == neutral. One-shot next-post reach modifier, assignment (not
        /// accumulation) on resolve, consumed exactly once per published post.</summary>
        public int NextPostReachBonusPercent = 0;

        /// <summary>Stable gear ids, sorted ascending on write. See SPEC-money-gear.md §5.1.</summary>
        public List<string> OwnedGearIds = new List<string>();

        /// <summary>Most-recent-first, capped at BalanceConfig.TopicHistoryLength.</summary>
        public List<string> RecentTopicIds = new List<string>();

        /// <summary>Most-recent-first, capped at EventConfig.EventHistoryLength (design)
        /// / MaxRecentEventIds (structural). Pushed at resolve, not at fire.</summary>
        public List<string> RecentEventIds = new List<string>();

        /// <summary>SPEC-content-creation.md §4.4: most-recent-first, capped at
        /// CreationConfig.CardHistoryLength (design) / MaxRecentCardIds (structural).
        /// Pushed at publish, with the chosen id only (a declined card stays offerable).</summary>
        public List<string> RecentCardIds = new List<string>();

        public List<ContentPiece> Posts = new List<ContentPiece>();

        /// <summary>SPEC-milestones.md §2.1: "" == no celebration owed. At most one,
        /// highest wins.</summary>
        public string PendingMilestoneId = "";

        /// <summary>SPEC-content-identity.md §3: cosmetic, TryGet-defaulted, never
        /// Require (house rule §6.1: Require* is only for entitlement/money-class
        /// data).</summary>
        public string Username = DefaultUsername;
        public int LastUsernameChangeTick = UsernameNeverChanged;

        /// <summary>Claimed-forever (§2.1). Sorted ascending ordinal on write, exactly
        /// like OwnedGearIds. Order in the file is irrelevant — MilestoneService reads
        /// catalog order.</summary>
        public List<string> ClaimedMilestoneIds = new List<string>();

        /// <summary>SPEC-content-mastery.md §7: per-topic XP, POCO list (GameState forbids
        /// Dictionary) -- mirrors List&lt;ContentPiece&gt;. Order in the file is irrelevant;
        /// written sorted ascending by topicId ordinal.</summary>
        public List<TopicMastery> TopicMasteries = new List<TopicMastery>();

        /// <summary>SPEC-content-mastery.md §5: one save key doing double duty (grace AND
        /// cooldown gate). PivotNeverAnnounced == never used.</summary>
        public int LastPivotAnnounceTick = PivotNeverAnnounced;

        /// <summary>SPEC-economy-migration.md §2.1 (Spec B, inert this dispatch —
        /// HustleService/BillService land with Spec B). Debt is not entitlement-class:
        /// TryGet, never Require (house rule §6.1).</summary>
        public long BillArrears = 0;

        /// <summary>0 == "never billed" (the grace week is BillConfig.FirstBillDay,
        /// Spec B). A v5 migration sets this to the migrated save's current day (R5),
        /// never 0, so an existing player always gets a fresh grace week.</summary>
        public int LastBillDay = 0;

        /// <summary>Mirrors PivotNeverAnnounced's device.</summary>
        public const int ConsequenceNever = -1;
        public int ConsequenceUntilDay = ConsequenceNever;

        public int HustleTicksUsedToday = 0;

        /// <summary>Spec B's "7 new keys" is amended to 6 by ruling R4 (Spec C §5.4):
        /// hustleDayIndex is deleted from the schema — DayRolloverService (Spec C, not
        /// yet built) resets HustleTicksUsedToday on DayAdvanced instead.</summary>
        public List<HustleRecord> Hustles = new List<HustleRecord>();

        /// <summary>SPEC-economy-time.md §9 (Spec C, inert this dispatch —
        /// DayRolloverService lands with Spec C part 2). Reset to 0 at every day
        /// boundary once that service exists.</summary>
        public long DayCashIn = 0;
        public long DayCashOut = 0;

        public const int DayStartFollowersUnset = -1;

        /// <summary>Resolved to state.Followers at DayRolloverService construction —
        /// the EnergyService-sentinel device, kept because it was the good part of
        /// that class (SPEC-economy-time.md §9).</summary>
        public int DayStartFollowers = DayStartFollowersUnset;
    }
}
