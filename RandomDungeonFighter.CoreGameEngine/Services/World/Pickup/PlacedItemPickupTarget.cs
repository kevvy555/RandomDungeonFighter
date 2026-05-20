using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class PlacedItemPickupTarget : IWorldPickupTarget
{
    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var digState = context.DigState;
        if (digState is null || digState.PlacedObjects.Count == 0)
            return WorldPickupAttempt.NotInRange;

        var filter = context.Filter;
        var objects = digState.PlacedObjects;
        for (var i = objects.Count - 1; i >= 0; i--)
        {
            if (filter is not null && !filter.Matches(PickupClickTargetKind.PlacedItem, i))
                continue;

            var obj = objects[i];
            if (!obj.IsActive || obj.Location != context.ActiveLocation)
                continue;
            if (obj.Location == PlacedLocationContext.Dungeon
                && (obj.DepthLevel != context.DepthLevel || obj.DungeonIndex != context.DungeonIndex))
                continue;
            if (!obj.Category.HasFlag(PlacedObjectCategory.Item)
                && !obj.Category.HasFlag(PlacedObjectCategory.Debris))
                continue;

            var item = context.CharacterService.ItemStorage.GetItem(obj.LinkedItemId);

            if (filter is null)
            {
                var localX = obj.Position.X - context.SegX * context.SegSize;
                var localY = obj.Position.Y - context.SegY * context.SegSize;
                var halfTiles = FloorDropDisplayMetrics.ComputeItemHalfExtentTiles(item);
                if (!context.Contains(PickupTileBounds.ForPlacedItem(localX, localY, halfTiles)))
                    continue;
            }
            var result = context.ItemPickup.TryPickupPlacedItem(context.Character, item, obj.DisplayName);

            if (result.FailReason == PickupFailReason.InvalidItem)
                return WorldPickupAttempt.Failed(result.Message);

            if (!result.Success)
                return WorldPickupAttempt.Failed(result.Message);

            objects.RemoveAt(i);
            return WorldPickupAttempt.Succeeded(result.Message);
        }

        return WorldPickupAttempt.NotInRange;
    }
}
