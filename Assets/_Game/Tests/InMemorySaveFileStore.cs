using System.IO;
using Game.Core.Saves;

namespace Game.Tests
{
    /// <summary>
    /// Test double for ISaveFileStore backed by a string field. Keeps the save/load
    /// pipeline testable without disk I/O. Lives in Game.Tests per SPEC-save-load.md
    /// §10 — no test-only type ships in Game.Core.
    /// </summary>
    public sealed class InMemorySaveFileStore : ISaveFileStore
    {
        private string _contents;
        private bool _hasSave;
        private string _backupContents;
        private bool _hasBackup;

        public bool ThrowOnRead { get; set; }
        public bool ThrowOnWrite { get; set; }

        public string DisplayPath => "memory://savegame.json";

        public string BackupContents => _backupContents;
        public bool HasBackup => _hasBackup;

        public void SeedContents(string contents)
        {
            _contents = contents;
            _hasSave = true;
        }

        public bool Exists() => _hasSave;

        public string Read()
        {
            if (ThrowOnRead) throw new IOException("Simulated read failure.");
            if (!_hasSave) throw new IOException("No save present.");
            return _contents;
        }

        public void WriteAtomic(string contents)
        {
            if (ThrowOnWrite) throw new IOException("Simulated write failure.");
            _contents = contents;
            _hasSave = true;
        }

        public string MoveToBackup()
        {
            if (!_hasSave) return null;
            _backupContents = _contents;
            _hasBackup = true;
            _contents = null;
            _hasSave = false;
            return "memory://savegame.json.bak";
        }
    }
}
