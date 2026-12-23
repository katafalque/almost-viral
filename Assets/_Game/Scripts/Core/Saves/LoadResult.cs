using System.Collections.Generic;

namespace Game.Core.Saves
{
    public sealed class LoadResult
    {
        public SaveLoadOutcome Outcome { get; }
        public GameState State { get; }
        public int LoadedFromVersion { get; }
        public IReadOnlyList<string> Warnings { get; }
        public string BackupPath { get; }
        public string FailureDetail { get; }

        /// <summary>SPEC-energy.md §6.1: additive trailing param (default 0) so no
        /// existing LoadResult construction breaks. The envelope's own savedAtUnixMs,
        /// carried through so GameBootstrap.ContinueGame can compute offline elapsed
        /// time without a second "last seen" field anywhere.</summary>
        public long SavedAtUnixMs { get; }

        public LoadResult(
            SaveLoadOutcome outcome,
            GameState state,
            int loadedFromVersion,
            IReadOnlyList<string> warnings,
            string backupPath,
            string failureDetail,
            long savedAtUnixMs = 0L)
        {
            Outcome = outcome;
            State = state;
            LoadedFromVersion = loadedFromVersion;
            Warnings = warnings ?? System.Array.Empty<string>();
            BackupPath = backupPath;
            FailureDetail = failureDetail;
            SavedAtUnixMs = savedAtUnixMs;
        }
    }
}
