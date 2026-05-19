using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class PlacedItemPickupTarget : IWorldPickupTarget
{
    private const float PickupRadius = 1.5f;

    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var digState = context.DigState;
        if (digState is null || digState.PlacedObjects.Count == 0)
            return WorldPickupAttempt.NotInRange;

        var objects = digState.PlacedObjects;
        for (var i = objects.Count - 1; i >= 0; i--)
        {
            var obj = objects[i];
            if (!obj.IsActive || obj.DepthLevel != context.DepthLevel)
                continue;
            if (!obj.Category.HasFlag(PlacedObjectCategory.Item))
                continue;

            var localX = obj.Position.X - context.SegX * context.SegSize;
            var localY = obj.Position.Y - context.SegY * context.SegSize;
            if (!context.IsWithinRadius(localX, localY, PickupRadius))
                continue;

            var item = context.CharacterService.ItemStorage.GetItem(obj.LinkedItemId);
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
