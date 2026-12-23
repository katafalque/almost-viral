using System.Collections.Generic;

namespace Game.Core.Saves
{
    public interface ISaveService
    {
        bool HasSave { get; }

        void Save(GameState state);

        /// <summary>knownTopicIds/knownGearIds/knownEventIds/knownMilestoneIds/
        /// knownHustleIds may be null to skip the respective checks.</summary>
        LoadResult Load(BalanceConfig cfg, IReadOnlyCollection<string> knownTopicIds, IReadOnlyCollection<string> knownGearIds = null, IReadOnlyCollection<string> knownEventIds = null, IReadOnlyCollection<string> knownMilestoneIds = null, IReadOnlyCollection<string> knownHustleIds = null);
    }
}
