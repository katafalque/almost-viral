using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Presentation.ViewModels
{
    /// <summary>SPEC-events.md §8: plain C# ViewModel, unit-testable without Play Mode —
    /// display-ready strings computed here, zero game logic in the View. AvatarTint/
    /// AvatarIcon are resolved by the caller (UIRootController.ResolveEventVisuals) from
    /// the EventSO by id, since Game.Core.EventDef cannot carry UnityEngine types.</summary>
    public sealed class EventCardViewModel
    {
        public string FromName { get; }
        public string BodyText { get; }
        public string KindLabel { get; }
        public Color AvatarTint { get; }
        public Sprite AvatarIcon { get; }
        public IReadOnlyList<string> ChoiceLabels { get; }

        public EventCardViewModel(EventDef def, Color avatarTint, Sprite avatarIcon)
        {
            FromName = def.FromName;
            BodyText = def.BodyText;
            KindLabel = KindLabelFor(def.Kind);
            AvatarTint = avatarTint;
            AvatarIcon = avatarIcon;

            var labels = new List<string>(def.Choices.Count);
            foreach (EventChoiceDef c in def.Choices) labels.Add(c.Label);
            ChoiceLabels = labels;
        }

        private static string KindLabelFor(EventKind kind)
        {
            switch (kind)
            {
                case EventKind.Collab: return "COLLAB OFFER";
                case EventKind.Viral: return "GOING VIRAL";
                case EventKind.Hater:
                case EventKind.Comment:
                default:
                    return "NEW COMMENT";
            }
        }

        /// <summary>SPEC-events.md §8.3: fixed order, omitting zero rows (the
        /// SummaryCardView rule). Numbers are the applied, post-clamp values.</summary>
        public static List<string> BuildResultRows(EventChoiceDef choice, EventEffects applied)
        {
            var rows = new List<string> { choice.ResultText };

            if (applied.FollowersDelta != 0)
            {
                string sign = applied.FollowersDelta > 0 ? "+" : "";
                rows.Add($"{sign}{applied.FollowersDelta} followers");
            }

            if (applied.NextPostReachBonusPercent != 0)
            {
                string sign = applied.NextPostReachBonusPercent > 0 ? "+" : "";
                rows.Add($"Next post: {sign}{applied.NextPostReachBonusPercent}% reach");
            }

            return rows;
        }
    }
}
