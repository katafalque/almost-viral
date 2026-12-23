using System.Collections.Generic;

namespace Game.Presentation.ViewModels
{
    /// <summary>Static content for the Concept screen's grid + chip row
    /// (SPEC-content-creation.md §10). Selection state (which topic/format is picked)
    /// and the live affinity/freshness readout are owned by <see
    /// cref="Flow.ConceptFlowState"/>, which re-binds the readout through
    /// <see cref="Views.ConceptScreenView"/> as the session updates -- this VM is
    /// only the 12+5 static option lists.</summary>
    public sealed class ConceptViewModel
    {
        public IReadOnlyList<ConceptTopicVM> Topics { get; }
        public IReadOnlyList<ConceptFormatVM> Formats { get; }

        public ConceptViewModel(IReadOnlyList<ConceptTopicVM> topics, IReadOnlyList<ConceptFormatVM> formats)
        {
            Topics = topics;
            Formats = formats;
        }
    }
}
