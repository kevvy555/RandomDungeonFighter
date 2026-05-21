using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public sealed class CorpseLootPickupTarget : IWorldPickupTarget
{
    /// <summary>
    /// Corpse loot is handled by the Graphics multi-item pickup popup; this target is not used for acquisition.
    /// </summary>
    public WorldPickupAttempt TryPickup(PickupTileContext context) =>
        WorldPickupAttempt.NotInRange;
}
