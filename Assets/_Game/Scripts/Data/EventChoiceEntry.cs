using System;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Inspector-editable choice for EventSO. Inline, NOT a separate asset
    /// (TrendWeightEntry precedent). SPEC-events.md §2.2: the zero-trap invariant —
    /// every effect field's neutral value is 0 (the reach modifier is authored as a
    /// PERCENT bonus, never a multiplier, so Unity's default-construction can never
    /// silently zero a post's reach).</summary>
    [Serializable]
    public struct EventChoiceEntry
    {
        [SerializeField] private string _label;
        [SerializeField, TextArea] private string _resultText;
        [SerializeField, Range(-500, 2000)] private int _followersDelta;
        [SerializeField, Range(-50, 100)] private int _nextPostReachBonusPercent;

        public string Label => _label;
        public string ResultText => _resultText;
        public int FollowersDelta => _followersDelta;
        public int NextPostReachBonusPercent => _nextPostReachBonusPercent;
    }
}
