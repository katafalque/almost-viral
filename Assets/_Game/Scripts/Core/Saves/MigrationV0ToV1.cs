using System.Collections.Generic;
using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>
    /// v0 (pre-versioning, retroactively defined) had no envelope, no schemaVersion,
    /// "topic" instead of "topicId", inline "tickLikes", no "recentTopicIds", and no
    /// "pendingFollowerFraction". See SPEC-save-load.md §4.7 and §6.2.
    /// </summary>
    public sealed class MigrationV0ToV1 : ISaveMigration
    {
        public int FromVersion => 0;

        public JsonValue Migrate(JsonValue root)
        {
            // v0 root *is* the state.
            JsonValue state = root;

            if (state.TryGet("posts", out JsonValue posts) && posts.Kind == JsonKind.Array)
            {
                foreach (JsonValue post in posts.Items)
                {
                    if (post.Kind != JsonKind.Object) continue;
                    post.Rename("topic", "topicId");
                    post.Remove("tickLikes");
                    if (!post.TryGet("pendingFollowerFraction", out _))
                    {
                        post["pendingFollowerFraction"] = JsonValue.Num(0.0);
                    }
                }
            }

            if (!state.TryGet("recentTopicIds", out _))
            {
                state["recentTopicIds"] = BuildRecentTopicIds(posts);
            }

            JsonValue newRoot = JsonValue.Object();
            newRoot["schemaVersion"] = JsonValue.Int(1);
            newRoot["savedAtUnixMs"] = JsonValue.Int(0);
            newRoot["ticksPerGameDay"] = JsonValue.Int(0);
            newRoot["state"] = state;
            return newRoot;
        }

        private static JsonValue BuildRecentTopicIds(JsonValue posts)
        {
            JsonValue result = JsonValue.Array();
            if (posts == null || posts.Kind != JsonKind.Array) return result;

            var sorted = new List<JsonValue>(posts.Items);
            sorted.Sort((a, b) =>
            {
                int ai = a.TryGet("postIndex", out JsonValue av) ? av.AsInt() : int.MinValue;
                int bi = b.TryGet("postIndex", out JsonValue bv) ? bv.AsInt() : int.MinValue;
                return bi.CompareTo(ai); // descending postIndex
            });

            foreach (JsonValue post in sorted)
            {
                if (post.TryGet("topicId", out JsonValue topicId))
                {
                    result.Add(JsonValue.Str(topicId.AsString()));
                }
            }
            return result;
        }
    }
}
