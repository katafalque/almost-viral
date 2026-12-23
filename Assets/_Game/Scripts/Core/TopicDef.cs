using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Pure mirror of TopicSO's simulation-relevant fields.</summary>
    public readonly struct TopicDef
    {
        public readonly string Id;
        public readonly float AudienceScale;
        public readonly float FreshnessResistance;

        /// <summary>SPEC-content-creation.md §4.2: 1-2 format ids this topic "shines" in.
        /// Never null (defaults to empty).</summary>
        public readonly IReadOnlyList<string> StrongFormatIds;

        /// <summary>1-2 format ids this topic "clashes" with. Never null (defaults to empty).</summary>
        public readonly IReadOnlyList<string> WeakFormatIds;

        /// <summary>Appended-optional ctor params (strongFormats/weakFormats default null
        /// -&gt; empty) so every existing `new TopicDef(id, scale, resistance)` call site
        /// and test compiles unchanged.</summary>
        public TopicDef(string id, float audienceScale, float freshnessResistance,
            IReadOnlyList<string> strongFormatIds = null, IReadOnlyList<string> weakFormatIds = null)
        {
            Id = id;
            AudienceScale = audienceScale;
            FreshnessResistance = freshnessResistance;
            StrongFormatIds = strongFormatIds ?? Array.Empty<string>();
            WeakFormatIds = weakFormatIds ?? Array.Empty<string>();
        }
    }
}
