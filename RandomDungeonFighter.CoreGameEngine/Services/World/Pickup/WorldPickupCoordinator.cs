using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Runs pickup targets in the same priority order as dungeon right-click dispatch.
/// </summary>
public sealed class WorldPickupCoordinator
{
    private readonly IReadOnlyList<IWorldPickupTarget> _targets;
    private readonly CorpseLootPickupTarget _corpse = new();
    private readonly DroppedWeaponPickupTarget _weapon = new();
    private readonly ResourceChunkPickupTarget _chunk = new();
    private readonly PlacedItemPickupTarget _placed = new();

    public WorldPickupCoordinator(IEnumerable<IWorldPickupTarget>? targets = null)
    {
        _targets = targets is not null
            ? targets.ToList()
            : new List<IWorldPickupTarget> { _corpse, _weapon, _chunk, _placed };
    }

    public WorldPickupAttempt TryPickupAt(PickupTileContext context)
    {
        foreach (var target in _targets)
        {
            var attempt = target.TryPickup(context);
            if (attempt.Handled)
                return attempt;
        }

        return WorldPickupAttempt.NotInRange;
    }

    public WorldPickupAttempt TryCorpseLoot(PickupTileContext context) => _corpse.TryPickup(context);

    public WorldPickupAttempt TryDroppedWeapon(PickupTileContext context) => _weapon.TryPickup(context);

    public WorldPickupAttempt TryResourceChunk(PickupTileContext context) => _chunk.TryPickup(context);

    public WorldPickupAttempt TryPlacedItem(PickupTileContext context) => _placed.TryPickup(context);
}
