using System.Collections.Generic;

namespace Game.Presentation.Room
{
    /// <summary>
    /// Pure tier -&gt; sprite-id selection for a gear line's room prop (SPEC-shop-room.md
    /// §4.4). Null/empty result means "draw nothing" (legal — e.g. mic/phone have no
    /// stock sprite). <see cref="RoomDioramaView"/> performs the identical selection over
    /// parallel Sprite/Vector2Int arrays; this is the unit-tested contract.
    /// </summary>
    public static class RoomPropSelection
    {
        public static string SpriteIdForTier(string stockSpriteId, IReadOnlyList<string> tierSpriteIds, int ownedTier)
        {
            if (ownedTier <= 0) return stockSpriteId;
            if (tierSpriteIds == null || tierSpriteIds.Count == 0) return stockSpriteId;

            int index = (ownedTier < tierSpriteIds.Count ? ownedTier : tierSpriteIds.Count) - 1;
            return tierSpriteIds[index];
        }
    }
}
