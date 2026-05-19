using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.Services.Models;

namespace RandomDungeonFighter.GraphicsEngine.Services.World.Pickup;

/// <summary>
/// Picks up salvage <see cref="DroppedPart"/> entries from the scene list.
/// </summary>
internal sealed class DroppedSalvagePartPickupTarget : IWorldPickupTarget
{
    private readonly List<DroppedPart> _droppedParts;
    private readonly IDefinitionStore? _definitionStore;
    private readonly WorldItemPickupService _itemPickup;
    private readonly CharacterService _characterService;

    public DroppedSalvagePartPickupTarget(
        List<DroppedPart> droppedParts,
        IDefinitionStore? definitionStore,
        WorldItemPickupService itemPickup,
        CharacterService characterService)
    {
        _droppedParts = droppedParts;
        _definitionStore = definitionStore;
        _itemPickup = itemPickup;
        _characterService = characterService;
    }

    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        if (_droppedParts.Count == 0 || _definitionStore is null)
            return WorldPickupAttempt.NotInRange;

        var filter = context.Filter;
        if (filter is not null && filter.Kind != PickupClickTargetKind.DroppedPart)
            return WorldPickupAttempt.NotInRange;

        for (var i = _droppedParts.Count - 1; i >= 0; i--)
        {
            if (filter is not null && !filter.Matches(PickupClickTargetKind.DroppedPart, i))
                continue;

            var drop = _droppedParts[i];
            if (!drop.IsActive || drop.DepthLevel != context.DepthLevel || drop.DungeonIndex != context.DungeonIndex)
                continue;

            if (filter is null)
            {
                var localX = drop.WorldX - context.SegX * context.SegSize;
                var localY = drop.WorldY - context.SegY * context.SegSize;
                if (!context.Contains(PickupTileBounds.StandardDropAt(localX, localY)))
                    continue;
            }

            var character = _characterService.GetCurrentCharacter();
            var result = _itemPickup.TryPickupSalvagePart(character, drop.Part, _definitionStore);
            if (!result.Success)
                return WorldPickupAttempt.Failed(result.Message);

            if (!result.RemoveFromWorld)
                return WorldPickupAttempt.Succeeded(result.Message);

            drop.Texture?.Dispose();
            _droppedParts.RemoveAt(i);
            return WorldPickupAttempt.Succeeded(result.Message);
        }

        return WorldPickupAttempt.NotInRange;
    }
}
