using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Single entry point for world floor pickup. When <see cref="PickupTileContext.Filter"/> is set,
/// dispatches to the matching target only (click-resolved). Otherwise walks targets in fallback order.
/// </summary>
public sealed class WorldPickupCoordinator
{
    private static readonly PickupClickTargetKind[] DefaultFallbackOrder =
    {
        PickupClickTargetKind.Corpse,
        PickupClickTargetKind.DroppedPart,
        PickupClickTargetKind.DroppedWeapon,
        PickupClickTargetKind.ResourceChunk,
        PickupClickTargetKind.PlacedBodyPart,
        PickupClickTargetKind.SceneDroppedLimb,
        PickupClickTargetKind.PlacedItem
    };

    private readonly IReadOnlyDictionary<PickupClickTargetKind, IWorldPickupTarget> _byKind;
    private readonly IReadOnlyList<PickupClickTargetKind> _fallbackOrder;

    public WorldPickupCoordinator(
        IEnumerable<KeyValuePair<PickupClickTargetKind, IWorldPickupTarget>>? targetsByKind = null,
        IEnumerable<PickupClickTargetKind>? fallbackOrder = null)
    {
        _byKind = targetsByKind?.ToDictionary(p => p.Key, p => p.Value)
            ?? new Dictionary<PickupClickTargetKind, IWorldPickupTarget>
            {
                [PickupClickTargetKind.Corpse] = new CorpseLootPickupTarget(),
                [PickupClickTargetKind.DroppedWeapon] = new DroppedWeaponPickupTarget(),
                [PickupClickTargetKind.ResourceChunk] = new ResourceChunkPickupTarget(),
                [PickupClickTargetKind.PlacedItem] = new PlacedItemPickupTarget()
            };
        _fallbackOrder = fallbackOrder is not null
            ? fallbackOrder.ToList()
            : DefaultFallbackOrder.ToList();
    }

    public WorldPickupAttempt TryPickupAt(PickupTileContext context)
    {
        if (context.Filter is { } filter)
        {
            if (!_byKind.TryGetValue(filter.Kind, out var target))
                return WorldPickupAttempt.NotInRange;

            return target.TryPickup(context);
        }

        foreach (var kind in _fallbackOrder)
        {
            if (!_byKind.TryGetValue(kind, out var target))
                continue;

            var attempt = target.TryPickup(context);
            if (attempt.Handled)
                return attempt;
        }

        return WorldPickupAttempt.NotInRange;
    }
}
