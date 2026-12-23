using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>
    /// v1 -> v2 adds money and gear. Config-free, mirroring MigrationV0ToV1 exactly. cash
    /// migrates to 0, not to EconomyConfig.StartingCash — migrations stay config-free (the
    /// v0-&gt;v1 precedent), and a v1 player resumes earning within seconds from their
    /// in-flight posts. See SPEC-money-gear.md §5.3.
    /// </summary>
    public sealed class MigrationV1ToV2 : ISaveMigration
    {
        public int FromVersion => 1;

        public JsonValue Migrate(JsonValue root)
        {
            root["schemaVersion"] = JsonValue.Int(2);

            JsonValue state = root["state"];

            if (!state.TryGet("cash", out _))
            {
                state["cash"] = JsonValue.Int(0);
            }
            if (!state.TryGet("ownedGearIds", out _))
            {
                state["ownedGearIds"] = JsonValue.Array();
            }

            if (state.TryGet("posts", out JsonValue posts) && posts.Kind == JsonKind.Array)
            {
                foreach (JsonValue post in posts.Items)
                {
                    if (post.Kind != JsonKind.Object) continue;
                    if (!post.TryGet("cashEarned", out _))
                    {
                        post["cashEarned"] = JsonValue.Int(0);
                    }
                    if (!post.TryGet("pendingCashMicros", out _))
                    {
                        post["pendingCashMicros"] = JsonValue.Int(0);
                    }
                }
            }

            return root;
        }
    }
}
