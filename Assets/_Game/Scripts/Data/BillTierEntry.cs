using System;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Inspector-editable bill tier for BillConfigSO. See SPEC-economy-income.md §3.1.</summary>
    [Serializable]
    public sealed class BillTierEntry
    {
        [SerializeField, Min(0)] private int _minFollowers;
        [SerializeField, Min(0)] private long _amount;
        [SerializeField] private string _id;

        public int MinFollowers => _minFollowers;
        public long Amount => _amount;
        public string Id => _id;
    }
}
