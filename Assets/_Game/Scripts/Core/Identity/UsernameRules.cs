using System.Text;

namespace Game.Core.Identity
{
    /// <summary>
    /// Pure rules for the player-chosen handle (SPEC-content-identity.md §2/§4). No
    /// UnityEngine reference. Validate evaluates structural rules 1-4 against the
    /// TRIMMED, ORIGINAL-CASE input (charset must accept both cases), then normalizes
    /// once for the list checks (5-6).
    /// </summary>
    public static class UsernameRules
    {
        public const int MinLength = 3;
        public const int MaxLength = 15;

        /// <summary>Lowercase -&gt; delete every '.' and '_' -&gt; leet-fold
        /// 0-&gt;o 1-&gt;i 3-&gt;e 4-&gt;a 5-&gt;s 7-&gt;t. Nothing else (rule 2 already bans
        /// non-ASCII, so no accent folding is needed). Trims first so a caller can pass
        /// either the raw or already-trimmed string.</summary>
        public static string Normalize(string raw)
        {
            string trimmed = (raw ?? string.Empty).Trim();
            var sb = new StringBuilder(trimmed.Length);
            foreach (char c in trimmed)
            {
                if (c == '.' || c == '_') continue;

                char lower = char.ToLowerInvariant(c);
                switch (lower)
                {
                    case '0': sb.Append('o'); break;
                    case '1': sb.Append('i'); break;
                    case '3': sb.Append('e'); break;
                    case '4': sb.Append('a'); break;
                    case '5': sb.Append('s'); break;
                    case '7': sb.Append('t'); break;
                    default: sb.Append(lower); break;
                }
            }
            return sb.ToString();
        }

        /// <summary>"@" + username, verbatim (not normalized) — the stored casing is
        /// what the player sees everywhere.</summary>
        public static string Display(string username) => "@" + username;

        /// <summary>Evaluated in exactly the §2 order; first failure wins.</summary>
        public static UsernameRejection Validate(string raw, IdentityConfig cfg)
        {
            string trimmed = (raw ?? string.Empty).Trim();

            if (trimmed.Length < MinLength) return UsernameRejection.TooShort;
            if (trimmed.Length > MaxLength) return UsernameRejection.TooLong;

            for (int i = 0; i < trimmed.Length; i++)
            {
                if (!IsLegalChar(trimmed[i])) return UsernameRejection.IllegalCharacter;
            }

            if (!IsAlphaNumeric(trimmed[0]) || !IsAlphaNumeric(trimmed[trimmed.Length - 1]))
            {
                return UsernameRejection.BadEdge;
            }

            for (int i = 0; i < trimmed.Length - 1; i++)
            {
                if (IsSeparator(trimmed[i]) && IsSeparator(trimmed[i + 1]))
                {
                    return UsernameRejection.DoubleSeparator;
                }
            }

            string normalized = Normalize(trimmed);

            if (cfg?.Blocklist != null)
            {
                foreach (string bad in cfg.Blocklist)
                {
                    if (!string.IsNullOrEmpty(bad) && normalized.Contains(bad))
                    {
                        return UsernameRejection.Blocked;
                    }
                }
            }

            if (cfg?.Reserved != null)
            {
                foreach (string reserved in cfg.Reserved)
                {
                    if (normalized == reserved) return UsernameRejection.Reserved;
                }
            }

            return UsernameRejection.None;
        }

        private static bool IsLegalChar(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')
                || c == '_' || c == '.';
        }

        private static bool IsAlphaNumeric(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
        }

        private static bool IsSeparator(char c) => c == '.' || c == '_';
    }
}
