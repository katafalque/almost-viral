using System.Collections.Generic;

namespace Game.Presentation.ViewModels
{
    public sealed class TopicSelectViewModel
    {
        public IReadOnlyList<TopicOptionVM> Options { get; }

        public TopicSelectViewModel(IReadOnlyList<TopicOptionVM> options)
        {
            Options = options;
        }
    }
}
