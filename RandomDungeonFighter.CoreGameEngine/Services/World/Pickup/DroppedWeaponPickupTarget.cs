namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class DroppedWeaponPickupTarget : IWorldPickupTarget
{
    private const float PickupRadius = 1.5f;

    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var monsters = context.MonsterService;
        if (monsters is null || monsters.DroppedItems.Count == 0)
            return WorldPickupAttempt.NotInRange;

        var items = monsters.DroppedItems;
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var drop = items[i];
            if (!drop.IsActive)
                continue;

            var localX = (float)(drop.X - context.SegX * context.SegSize);
            var localY = (float)(drop.Y - context.SegY * context.SegSize);
            if (!context.IsWithinRadius(localX, localY, PickupRadius))
                continue;

            var character = context.Character;
            var item = monsters.ItemStorage?.GetItem(drop.ItemId);
            var result = context.ItemPickup.TryPickupDroppedWeapon(character, item, drop.SourceSpeciesId);
            if (!result.Success)
                return WorldPickupAttempt.Failed(result.Message);

            monsters.RemoveDroppedItem(i);
            return WorldPickupAttempt.Succeeded(result.Message);
        }

        return WorldPickupAttempt.NotInRange;
    }
}
