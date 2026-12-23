using System.IO;
using System.Text;

namespace Game.Core.Saves
{
    /// <summary>
    /// System.IO-backed store. The absolute path is supplied by the Presentation
    /// adapter (Application.persistentDataPath) — this type itself uses only
    /// System.IO, so Game.Core stays engine-free.
    /// </summary>
    public sealed class FileSaveFileStore : ISaveFileStore
    {
        private readonly string _path;
        private readonly string _tmpPath;
        private readonly string _bakPath;

        // No BOM: WriteAtomic writes UTF8 bytes without a byte-order mark.
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        public FileSaveFileStore(string absoluteFilePath)
        {
            _path = absoluteFilePath;
            _tmpPath = absoluteFilePath + ".tmp";
            _bakPath = absoluteFilePath + ".bak";
        }

        public string DisplayPath => _path;

        public bool Exists() => File.Exists(_path);

        public string Read()
        {
            return File.ReadAllText(_path, Utf8NoBom);
        }

        public void WriteAtomic(string contents)
        {
            string dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            using (var fs = new FileStream(_tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Utf8NoBom.GetBytes(contents);
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(flushToDisk: true);
            }

            try
            {
                // The 3-arg File.Move(src, dest, overwrite:true) — spec §4's suggested
                // atomic rename(2)-on-Unix path — is not available under this project's
                // Editor API compatibility profile (CS1739 at compile time). Falling
                // back unconditionally to the spec's own "delete then move" fallback
                // path instead; logged as a deviation in the phase report.
                if (File.Exists(_path)) File.Delete(_path);
                File.Move(_tmpPath, _path);
            }
            finally
            {
                if (File.Exists(_tmpPath))
                {
                    try { File.Delete(_tmpPath); } catch (IOException) { /* best effort */ }
                }
            }
        }

        public string MoveToBackup()
        {
            if (!File.Exists(_path)) return null;

            if (File.Exists(_bakPath)) File.Delete(_bakPath);
            File.Move(_path, _bakPath);
            return _bakPath;
        }
    }
}
