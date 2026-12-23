namespace Game.Core
{
    /// <summary>Why TryPublishPost refused (SPEC-energy.md §2.2/§8).</summary>
    public enum PublishBlockReason
    {
        None,
        InsufficientEnergy,

        /// <summary>SPEC-economy-costs.md §3: the format+budget-tier cost exceeds
        /// Wallet.Cash. Append-only (house rule), numeric value 2.</summary>
        InsufficientFunds,
    }
}
