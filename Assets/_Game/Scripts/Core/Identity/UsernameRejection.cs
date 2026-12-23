namespace Game.Core.Identity
{
    /// <summary>
    /// SPEC-content-identity.md §4. Structural/list rejections (TooShort..Reserved) are
    /// produced by <see cref="UsernameRules.Validate"/>, in that exact evaluated order
    /// (first failure wins). Unchanged/CooldownActive are produced only by
    /// <see cref="IdentityService.TryRename"/>, which wraps Validate with the no-op and
    /// cooldown rules — they never come out of Validate itself.
    /// </summary>
    public enum UsernameRejection
    {
        None,
        TooShort,
        TooLong,
        IllegalCharacter,
        BadEdge,
        DoubleSeparator,
        Blocked,
        Reserved,
        Unchanged,
        CooldownActive,
    }
}
