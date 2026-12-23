using Game.Core.Saves.Json;

namespace Game.Core.Saves
{
    /// <summary>
    /// v4 -&gt; v5 adds the player-chosen username (SPEC-content-identity.md §5).
    /// Config-free, mirrors MigrationV3ToV4 line for line. Both keys are belt-and-braces
    /// TryGet-defaulted, never Require (a handle is cosmetic, not an entitlement).
    /// Specs riding v5 after this one (pacing's BurnoutPermille, and future E/F keys)
    /// append their own TryGet-defaulted keys to the codec WITHOUT bumping this
    /// migration again — there is no v6 for this generation of specs.
    /// </summary>
    public sealed class MigrationV4ToV5 : ISaveMigration
    {
        public int FromVersion => 4;

        public JsonValue Migrate(JsonValue root)
        {
            root["schemaVersion"] = JsonValue.Int(5);

            JsonValue state = root["state"];

            if (!state.TryGet("username", out _))
            {
                state["username"] = JsonValue.Str(GameState.DefaultUsername);
            }
            if (!state.TryGet("lastUsernameChangeTick", out _))
            {
                state["lastUsernameChangeTick"] = JsonValue.Int(GameState.UsernameNeverChanged);
            }

            // SPEC-content-mastery.md §7.1: rides the same v4->v5 migration (config-free,
            // no v6 for this generation of specs).
            if (!state.TryGet("lastPivotAnnounceTick", out _))
            {
                state["lastPivotAnnounceTick"] = JsonValue.Int(GameState.PivotNeverAnnounced);
            }
            if (!state.TryGet("masteryXp", out _))
            {
                state["masteryXp"] = JsonValue.Array();
            }

            // SPEC-content-scores.md §5.1 / SPEC-content-creation.md §8: belt-and-braces
            // (SaveCodec.Read already TryGet-defaults these) -- production/engagement
            // mean-fill from the post's OWN creativity/freshness/visuals, formatId/
            // polishCardId default to "".
            if (state.TryGet("posts", out JsonValue posts) && posts.Kind == JsonKind.Array)
            {
                foreach (JsonValue post in posts.Items)
                {
                    int creativity = post.TryGet("creativity", out JsonValue c) ? c.AsInt() : 0;
                    int freshness = post.TryGet("freshness", out JsonValue f) ? f.AsInt() : 0;
                    int visuals = post.TryGet("visuals", out JsonValue v) ? v.AsInt() : 0;
                    int mean = (int)MathUtil.RoundHalfAway((creativity + freshness + visuals) / 3.0);

                    if (!post.TryGet("production", out _)) post["production"] = JsonValue.Int(mean);
                    if (!post.TryGet("engagement", out _)) post["engagement"] = JsonValue.Int(mean);
                    if (!post.TryGet("formatId", out _)) post["formatId"] = JsonValue.Str("");
                    if (!post.TryGet("polishCardId", out _)) post["polishCardId"] = JsonValue.Str("");

                    // SPEC-content-mastery.md §7.2: a legacy post never hyped, never churned.
                    if (!post.TryGet("wasHyped", out _)) post["wasHyped"] = JsonValue.Bool(false);
                    if (!post.TryGet("hypeBonusLikes", out _)) post["hypeBonusLikes"] = JsonValue.Int(0);
                    if (!post.TryGet("offSpecChurn", out _)) post["offSpecChurn"] = JsonValue.Int(0);
                }
            }

            // SPEC-content-mastery.md §7.1: recentCardIds rides the v5 array block.
            if (!state.TryGet("recentCardIds", out _))
            {
                state["recentCardIds"] = JsonValue.Array();
            }

            return root;
        }
    }
}
