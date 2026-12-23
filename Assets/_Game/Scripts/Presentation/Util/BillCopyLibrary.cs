using System.Collections.Generic;
using Game.Data;

namespace Game.Presentation.Util
{
    /// <summary>PLAN-economy-pacing-v2 Phase 4 items 3/6, content wired from
    /// CONTENT-PACK-economy-v1.md §3 (bills) — the only place this copy becomes text.
    /// BillService's events carry amounts, not tier ids, so <see cref="TierIdFor"/>
    /// resolves the id by matching CurrentTierAmount against the shipped
    /// BillConfigSO (GameBootstrap.BillConfigAsset) -- the exact ids the pack's table
    /// keys on (bill_room_and_wifi / bill_better_internet / bill_actual_studio).</summary>
    public static class BillCopyLibrary
    {
        public static string TierIdFor(IReadOnlyList<BillTierEntry> tiers, long tierAmount)
        {
            for (int i = 0; i < tiers.Count; i++)
            {
                if (tiers[i] != null && tiers[i].Amount == tierAmount) return tiers[i].Id;
            }
            return "";
        }

        /// <summary>CONTENT-PACK-economy-v1.md §3.1.</summary>
        public static string PaidLine(string tierId, long tierAmount)
        {
            switch (tierId)
            {
                case "bill_room_and_wifi":
                    return $"RENT PAID · −${NumberFormatter.FormatCount(tierAmount)} — the room and the wifi live another week.";
                case "bill_better_internet":
                    return $"PAID · −${NumberFormatter.FormatCount(tierAmount)} — upload speeds worth crying over slightly less.";
                case "bill_actual_studio":
                    return $"PAID · −${NumberFormatter.FormatCount(tierAmount)} — you pay rent on a room you film in. That's a business.";
                default:
                    return $"RENT PAID · −${NumberFormatter.FormatCount(tierAmount)}";
            }
        }

        /// <summary>CONTENT-PACK-economy-v1.md §3.3. isSecondConsecutive: the due amount
        /// exceeded the plain tier amount, i.e. the player was already carrying arrears
        /// into this charge (BillService.ChargeBill clamps arrears to the tier amount,
        /// so this is the only reliable signal from the event's own numbers).</summary>
        public static string MissedLine(bool isSecondConsecutive)
        {
            return isSecondConsecutive
                ? "Your landlord has stopped asking, which is somehow worse."
                : "RENT MISSED — noodle week begins.";
        }

        /// <summary>CONTENT-PACK-economy-v1.md §3.4 (the "dig-out" toast — additive,
        /// not specced, kept per the pack's §7.5 recommendation).</summary>
        public static string DigOutLine(long amountPaid)
        {
            return $"ALL SQUARE · −${NumberFormatter.FormatCount(amountPaid)} — the noodles were starting to taste normal.";
        }

        /// <summary>SPEC-economy-income.md §8's exact fixed format — "deliberately no
        /// flavor variants" per the content pack §3.2, so this is the only line here
        /// that is not sourced from the pack's table.</summary>
        public static string DueSoonLine(long amountDue, int daysUntil, long cashOnHand)
        {
            return $"RENT IN {daysUntil} DAY{(daysUntil == 1 ? "" : "S")} · ${NumberFormatter.FormatCount(amountDue)} · YOU HAVE ${NumberFormatter.FormatCount(cashOnHand)}";
        }

        /// <summary>Shop Bills view "NEXT: $40 · IN 3 DAYS" line (SPEC-economy-income.md
        /// §8). "DUE NOW" when daysUntil is 0 (charges at the next tick boundary).</summary>
        public static string NextDueLine(long amount, int daysUntil)
        {
            return daysUntil <= 0
                ? $"NEXT: ${NumberFormatter.FormatCount(amount)} · DUE NOW"
                : $"NEXT: ${NumberFormatter.FormatCount(amount)} · IN {daysUntil} DAY{(daysUntil == 1 ? "" : "S")}";
        }
    }
}
