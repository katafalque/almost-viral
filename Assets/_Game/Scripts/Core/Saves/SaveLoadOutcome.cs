namespace Game.Core.Saves
{
    public enum SaveLoadOutcome
    {
        /// <summary>GameState non-null and valid.</summary>
        Loaded,

        /// <summary>First run — caller creates a fresh state.</summary>
        NoSaveFound,

        /// <summary>Unreadable/malformed/hard-invalid; a .bak was written.</summary>
        RecoveredFromCorruption,

        /// <summary>schemaVersion > CurrentSchemaVersion; a .bak was written.</summary>
        RecoveredFromFutureVersion,
    }
}
