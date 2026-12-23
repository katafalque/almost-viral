namespace Game.Core
{
    /// <summary>Result of SimulationFacade.TryPublishPost (SPEC-energy.md §2.2/§8).
    /// On a blocked attempt nothing in GameState is mutated — Piece is null,
    /// Shortfall is CostPerPost - Current.</summary>
    public readonly struct PublishAttempt
    {
        public readonly bool Success;
        public readonly ContentPiece Piece;
        public readonly PublishBlockReason Reason;
        public readonly int Shortfall;

        public PublishAttempt(bool success, ContentPiece piece, PublishBlockReason reason, int shortfall)
        {
            Success = success;
            Piece = piece;
            Reason = reason;
            Shortfall = shortfall;
        }
    }
}
