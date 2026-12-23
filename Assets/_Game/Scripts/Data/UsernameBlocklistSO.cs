using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// SPEC-content-identity.md §2/§3: 26 blocklist entries (substring match on the
    /// normalized form) + reserved entries (exact match). Content lives entirely in the
    /// asset — this SO carries no logic, exposed via IdentityConfigSO.ToCore().
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Username Blocklist", fileName = "UsernameBlocklist")]
    public sealed class UsernameBlocklistSO : ScriptableObject
    {
        [SerializeField] private List<string> _blocked = new List<string>();
        [SerializeField] private List<string> _reserved = new List<string>();

        public IReadOnlyList<string> Blocked => _blocked;
        public IReadOnlyList<string> Reserved => _reserved;
    }
}
