using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>A single-version migration operating on the parsed JSON node tree.</summary>
    public interface ISaveMigration
    {
        /// <summary>Migrates FromVersion -> FromVersion + 1.</summary>
        int FromVersion { get; }

        /// <summary>Operates on the parsed node tree; may return a new root.</summary>
        JsonValue Migrate(JsonValue root);
    }
}
