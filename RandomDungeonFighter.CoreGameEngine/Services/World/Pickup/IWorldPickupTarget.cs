namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

public interface IWorldPickupTarget
{
    WorldPickupAttempt TryPickup(PickupTileContext context);
}
