namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class DroppedWeaponPickupTarget : IWorldPickupTarget
{
    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var monsters = context.MonsterService;
        if (monsters is null || monsters.DroppedItems.Count == 0)
            return WorldPickupAttempt.NotInRange;

        var filter = context.Filter;
        var items = monsters.DroppedItems;
        for (var i = items.Count - 1; i >= 0; i--)
        {
            if (filter is not null && !filter.Matches(PickupClickTargetKind.DroppedWeapon, i))
                continue;

            var drop = items[i];
            if (!drop.IsActive)
                continue;

            if (filter is null)
            {
                var localX = (float)(drop.X - context.SegX * context.SegSize);
                var localY = (float)(drop.Y - context.SegY * context.SegSize);
                if (!context.Contains(PickupTileBounds.StandardDropAt(localX, localY)))
                    continue;
            }

            var character = context.Character;
            var item = monsters.ItemStorage?.GetItem(drop.ItemId);
            var result = context.ItemPickup.TryPickupDroppedWeapon(character, item, drop.SourceSpeciesId);
            if (!result.Success)
                return WorldPickupAttempt.Failed(result.Message);

            var pickedItemId = drop.ItemId;
            monsters.RemoveDroppedItem(i);
            return WorldPickupAttempt.Succeeded(result.Message, pickedItemId);
        }

        return WorldPickupAttempt.NotInRange;
    }
}
