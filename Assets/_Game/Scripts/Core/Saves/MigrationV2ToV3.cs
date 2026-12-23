using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>
    /// v2 -> v3 adds energy. Config-free, mirrors MigrationV1ToV2 line for line
    /// (SPEC-energy.md §6.2/§6.3): "energy" is a RequireInt key, so its absence forces
    /// a migration. SPEC-economy-migration.md §3: v6 removes "energy" from the schema
    /// entirely, but this v2-&gt;v3 STEP must keep writing it — the chain runs
    /// v2->v3->v4->v5->v6, and it is v6 that removes the key, not this step. The
    /// historical sentinel therefore now lives here, as a private constant on the
    /// migration that owns the historical v3 schema, not on live GameState.
    /// </summary>
    public sealed class MigrationV2ToV3 : ISaveMigration
    {
        public int FromVersion => 2;

        /// <summary>The historical v3-v5 "energy" sentinel (same value GameState.Energy
        /// used to default to). Belongs to the historical schema, not to live state —
        /// GameState.Energy/EnergyUnset no longer exist (SPEC-economy-time.md §3.1).</summary>
        private const int EnergySentinel = -1;

        public JsonValue Migrate(JsonValue root)
        {
            root["schemaVersion"] = JsonValue.Int(3);

            JsonValue state = root["state"];

            if (!state.TryGet("energy", out _))
            {
                state["energy"] = JsonValue.Int(EnergySentinel);
            }

            return root;
        }
    }
}
