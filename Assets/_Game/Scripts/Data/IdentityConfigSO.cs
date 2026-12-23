using System.Collections.Generic;
using Game.Core.Identity;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Mirrors IdentityConfig. See SPEC-content-identity.md §3.</summary>
    [CreateAssetMenu(menuName = "Influence/Identity Config", fileName = "IdentityConfig")]
    public sealed class IdentityConfigSO : ScriptableObject
    {
        [SerializeField] private int _renameCooldownDays = 7;
        [SerializeField] private UsernameBlocklistSO _blocklist;

        public int RenameCooldownDays => _renameCooldownDays;
        public UsernameBlocklistSO Blocklist => _blocklist;

        public IdentityConfig ToCore()
        {
            IReadOnlyList<string> blocked = _blocklist != null ? _blocklist.Blocked : new List<string>();
            IReadOnlyList<string> reserved = _blocklist != null ? _blocklist.Reserved : new List<string>();

            return new IdentityConfig
            {
                RenameCooldownDays = _renameCooldownDays,
                Blocklist = new List<string>(blocked),
                Reserved = new List<string>(reserved),
            };
        }
    }
}
