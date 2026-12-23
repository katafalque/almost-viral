namespace Game.Core.Identity
{
    /// <summary>Exact copy map pinned by SPEC-content-identity.md §4/test A23 — guards
    /// against silent string drift.</summary>
    public static class UsernameCopy
    {
        public static string For(UsernameRejection r, int daysRemaining = 0)
        {
            switch (r)
            {
                case UsernameRejection.TooShort:
                    return "A bit short — 3 characters or more.";
                case UsernameRejection.TooLong:
                    return "That's a long one — 15 characters max.";
                case UsernameRejection.IllegalCharacter:
                    return "Letters, numbers, dot and underscore only.";
                case UsernameRejection.BadEdge:
                    return "Start and end with a letter or number.";
                case UsernameRejection.DoubleSeparator:
                    return "No double dots or underscores.";
                case UsernameRejection.Blocked:
                    return "Let's try another one.";
                case UsernameRejection.Reserved:
                    return "That one's taken by the app. Try another.";
                case UsernameRejection.CooldownActive:
                    return $"You can change your handle again in {daysRemaining} day(s).";
                case UsernameRejection.None:
                case UsernameRejection.Unchanged:
                default:
                    return "";
            }
        }
    }
}
