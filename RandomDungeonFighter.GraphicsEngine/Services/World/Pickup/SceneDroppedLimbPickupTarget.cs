using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Services.World.Pickup;

/// <summary>
/// Picks up scene <see cref="DroppedLimb"/> entries (arena / non-placed-object sink).
/// </summary>
internal sealed class SceneDroppedLimbPickupTarget : IWorldPickupTarget
{
    private readonly List<DroppedLimb> _droppedLimbs;
    private readonly CharacterService _characterService;
    private readonly WorldItemPickupService _itemPickup;

    public SceneDroppedLimbPickupTarget(
        List<DroppedLimb> droppedLimbs,
        CharacterService characterService,
        WorldItemPickupService itemPickup)
    {
        _droppedLimbs = droppedLimbs;
        _characterService = characterService;
        _itemPickup = itemPickup;
    }

    public WorldPickupAttempt TryPickup(PickupTileContext context)
    {
        if (_droppedLimbs.Count == 0)
            return WorldPickupAttempt.NotInRange;

        var filter = context.Filter;
        if (filter is not null && filter.Kind != PickupClickTargetKind.SceneDroppedLimb)
            return WorldPickupAttempt.NotInRange;

        for (var i = _droppedLimbs.Count - 1; i >= 0; i--)
        {
            if (filter is not null && !filter.Matches(PickupClickTargetKind.SceneDroppedLimb, i))
                continue;

            var limb = _droppedLimbs[i];
            if (limb.DepthLevel != context.DepthLevel)
                continue;

            if (filter is null)
            {
                var localX = limb.WorldX - context.SegX * context.SegSize;
                var localY = limb.WorldY - context.SegY * context.SegSize;
                var drawPx = FloorDropPickupBounds.LimbDrawSizePx(limb.PartType, limb.DrawSize);
                if (!context.Contains(FloorDropPickupBounds.ForLimb(localX, localY, drawPx, context.TileSize)))
                    continue;
            }

            var character = _characterService.GetCurrentCharacter();
            if (character is null)
                return WorldPickupAttempt.Failed("No character!");

            var held = new HeldBodyPart
            {
                ObjectId = EntityId.New(),
                DisplayName = $"Severed {limb.PartType}",
                SpeciesId = "unknown",
                PrimaryMaterialId = new DefinitionId("unknown"),
                PartType = limb.PartType,
                PickupMassKg = limb.Mass,
                Width = 0.1,
                Height = 0.15,
                Depth = 0.05
            };
            var limbResult = _itemPickup.TryPickupHeldBodyPart(character, held);
            if (!limbResult.Success)
                return WorldPickupAttempt.Failed(limbResult.Message);

            _droppedLimbs.RemoveAt(i);
            return WorldPickupAttempt.Succeeded(limbResult.Message);
        }

        return WorldPickupAttempt.NotInRange;
    }
}
