using System;

namespace Game.Core.Saves.Json
{
    /// <summary>
    /// Thrown for any malformed or hard-invalid save data — unparseable JSON, wrong
    /// shape, or a JsonValue accessor used against the wrong kind. Never escapes
    /// SaveService.Load; every catch site there converts this into a LoadResult.
    /// </summary>
    public sealed class SaveFormatException : Exception
    {
        public int LineNumber { get; }
        public int Column { get; }

        public SaveFormatException(string message, int lineNumber = 0, int column = 0)
            : base(message)
        {
            LineNumber = lineNumber;
            Column = column;
        }
    }
}
