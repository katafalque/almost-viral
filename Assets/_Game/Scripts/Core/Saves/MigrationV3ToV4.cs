using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>
    /// v3 -> v4 adds milestones. Config-free, mirrors MigrationV2ToV3 line for line
    /// (SPEC-milestones.md §6.4): "claimedMilestoneIds" is the Require key (the
    /// migration gate — the correct claim set needs the catalog, which migrations
    /// never see; resolved at MilestoneService construction, §4.3).
    /// "pendingMilestoneId" is belt-and-braces so a migrated file matches the
    /// freshly-saved shape exactly.
    /// </summary>
    public sealed class MigrationV3ToV4 : ISaveMigration
    {
        public int FromVersion => 3;

        public JsonValue Migrate(JsonValue root)
        {
            root["schemaVersion"] = JsonValue.Int(4);

            JsonValue state = root["state"];

            if (!state.TryGet("claimedMilestoneIds", out _))
            {
                state["claimedMilestoneIds"] = JsonValue.Array();
            }
            if (!state.TryGet("pendingMilestoneId", out _))
            {
                state["pendingMilestoneId"] = JsonValue.Str("");
            }

            return root;
        }
    }
}
