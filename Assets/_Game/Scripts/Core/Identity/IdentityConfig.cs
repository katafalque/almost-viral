using System;
using System.Collections.Generic;

namespace Game.Core.Identity
{
    /// <summary>
    /// Pure mirror of IdentityConfigSO (SPEC-content-identity.md §3). Blocklist/Reserved
    /// are normalized, lowercase content — the asset supplies them; Default() ships empty
    /// lists so the frozen unit-test fixture never accidentally encodes a word list.
    /// </summary>
    public sealed class IdentityConfig
    {
        public int RenameCooldownDays = 7;
        public IReadOnlyList<string> Blocklist = Array.Empty<string>();
        public IReadOnlyList<string> Reserved = Array.Empty<string>();

        public static IdentityConfig Default()
        {
            return new IdentityConfig
            {
                RenameCooldownDays = 7,
                Blocklist = Array.Empty<string>(),
                Reserved = Array.Empty<string>(),
            };
        }
    }
}
