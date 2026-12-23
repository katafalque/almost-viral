namespace Game.Core.Saves
{
    /// <summary>
    /// Where the save bytes live. Implemented by FileSaveFileStore (Core, System.IO
    /// only) and by InMemorySaveFileStore (Game.Tests, no test-only type ships in Core).
    /// </summary>
    public interface ISaveFileStore
    {
        bool Exists();

        /// <summary>Throws System.IO.IOException on failure.</summary>
        string Read();

        /// <summary>Temp file + rename; throws System.IO.IOException on failure.</summary>
        void WriteAtomic(string contents);

        /// <summary>Moves save -> .bak, returns the backup path; null if no save existed.</summary>
        string MoveToBackup();

        /// <summary>For logs only.</summary>
        string DisplayPath { get; }
    }
}
