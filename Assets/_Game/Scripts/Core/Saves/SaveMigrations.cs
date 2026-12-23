using System.Collections.Generic;

namespace Game.Core.Saves
{
    public static class SaveMigrations
    {
        public static IReadOnlyList<ISaveMigration> All { get; } = new List<ISaveMigration>
        {
            new MigrationV0ToV1(),
            new MigrationV1ToV2(),
            new MigrationV2ToV3(),
            new MigrationV3ToV4(),
            new MigrationV4ToV5(),
            new MigrationV5ToV6(),
        };
    }
}
