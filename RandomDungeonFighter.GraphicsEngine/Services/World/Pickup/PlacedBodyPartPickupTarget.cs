using System;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Services.World.Pickup;

/// <summary>
/// Picks up body-part <see cref="PlacedObject"/> entries from dig state.
/// </summary>
internal sealed class PlacedBodyPartPickupTarget : IWorldPickupTarget
{
    private readonly CharacterService _characterService;
    private readonly WorldItemPickupService _itemPickup;

    public PlacedBodyPartPickupTarget(CharacterService characterService, WorldItemPickupService itemPickup)
    {
        _characterService = characterService;
        _itemPickup = itemPickup;
    }

    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        var digState = context.DigState;
        if (digState is null || digState.PlacedObjects.Count == 0)
            return WorldPickupAttempt.NotInRange;

        var filter = context.Filter;
        if (filter is not null && filter.Kind != PickupClickTargetKind.PlacedBodyPart)
            return WorldPickupAttempt.NotInRange;

        var objects = digState.PlacedObjects;
        for (var i = objects.Count - 1; i >= 0; i--)
        {
            if (filter is not null && !filter.Matches(PickupClickTargetKind.PlacedBodyPart, i))
                continue;

            var limb = objects[i];
            if (!limb.IsActive || limb.Location != context.ActiveLocation)
                continue;
            if (limb.Location == PlacedLocationContext.Dungeon
                && limb.DepthLevel != context.DepthLevel)
                continue;
            if (!limb.Category.HasFlag(PlacedObjectCategory.BodyPart))
                continue;

            if (filter is null)
            {
                var localX = limb.Position.X - context.SegX * context.SegSize;
                var localY = limb.Position.Y - context.SegY * context.SegSize;
                var partType = Enum.TryParse<BodyPartType>(limb.PartType, out var parsed)
                    ? parsed
                    : BodyPartType.Head;
                var drawPx = SeveredLimbManager.PartTypeToSize(partType);
                if (!context.Contains(FloorDropPickupBounds.ForLimb(localX, localY, drawPx, context.TileSize)))
                    continue;
            }

            var character = _characterService.GetCurrentCharacter();
            if (character is null)
                return WorldPickupAttempt.Failed("No character!");

            var held = WorldItemPickupService.FromPlacedBodyPart(limb);
            var limbResult = _itemPickup.TryPickupHeldBodyPart(character, held);
            if (!limbResult.Success)
                return WorldPickupAttempt.Failed(limbResult.Message);

            objects.RemoveAt(i);
            return WorldPickupAttempt.Succeeded(limbResult.Message);
        }

        return WorldPickupAttempt.NotInRange;
    }
}
