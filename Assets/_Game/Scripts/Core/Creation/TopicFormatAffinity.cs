using System.Collections.Generic;

namespace Game.Core.Creation
{
    /// <summary>SPEC-content-creation.md §4.2: sparse, authored-on-the-topic affinity.
    /// Unlisted = Neutral; unknown formatId is inert (S9 semantics), never an error.</summary>
    public static class TopicFormatAffinity
    {
        public static int AffinityPermille(TopicDef topic, string formatId, CreationConfig cfg)
        {
            if (!string.IsNullOrEmpty(formatId))
            {
                if (Contains(topic.StrongFormatIds, formatId)) return cfg.StrongAffinityPermille;
                if (Contains(topic.WeakFormatIds, formatId)) return cfg.WeakAffinityPermille;
            }
            return cfg.NeutralAffinityPermille;
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            if (ids == null) return false;
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id) return true;
            }
            return false;
        }
    }
}
