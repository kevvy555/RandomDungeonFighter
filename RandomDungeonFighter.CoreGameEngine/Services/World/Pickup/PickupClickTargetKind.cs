namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Floor pickup categories in ascending draw order (corpse lowest, placed item highest).
/// </summary>
public enum PickupClickTargetKind
{
    Corpse = 0,
    DroppedPart = 1,
    DroppedWeapon = 2,
    ResourceChunk = 3,
    PlacedBodyPart = 4,
    SceneDroppedLimb = 5,
    PlacedItem = 6
}
