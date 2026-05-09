using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

public enum DropPlacementMode
{
    ImmediatePoint = 0,
    BallisticLanding = 1
}

public readonly record struct DropActorContext(
    float WorldX,
    float WorldY,
    int DepthLevel,
    int DungeonIndex,
    string SourceSpeciesId);

public readonly record struct DropLocation(
    float WorldX,
    float WorldY,
    int DepthLevel,
    int DungeonIndex);

/// <summary>
/// Shared drop pipeline for item/material/body-part world placement.
/// Keeps Core-side drop registration in one location.
/// </summary>
public sealed class WorldDropService
{
    private readonly IList<DroppedItemEntity> _droppedItems;
    private readonly IList<ResourceChunkEntity> _resourceChunks;
    private readonly IList<PlacedObject> _placedObjects;
    private readonly Func<float, float, int, int, DropLocation>? _ballisticResolver;

    public WorldDropService(
        IList<DroppedItemEntity> droppedItems,
        IList<ResourceChunkEntity> resourceChunks,
        IList<PlacedObject> placedObjects,
        Func<float, float, int, int, DropLocation>? ballisticResolver = null)
    {
        _droppedItems = droppedItems ?? throw new ArgumentNullException(nameof(droppedItems));
        _resourceChunks = resourceChunks ?? throw new ArgumentNullException(nameof(resourceChunks));
        _placedObjects = placedObjects ?? throw new ArgumentNullException(nameof(placedObjects));
        _ballisticResolver = ballisticResolver;
    }

    public DropLocation ResolveLocation(DropActorContext actor, DropPlacementMode mode)
    {
        if (mode == DropPlacementMode.BallisticLanding && _ballisticResolver is not null)
            return _ballisticResolver(actor.WorldX, actor.WorldY, actor.DepthLevel, actor.DungeonIndex);

        return new DropLocation(actor.WorldX, actor.WorldY, actor.DepthLevel, actor.DungeonIndex);
    }

    public DroppedItemEntity DropItem(
        ItemInstance item,
        DropActorContext actor,
        DropPlacementMode mode = DropPlacementMode.ImmediatePoint)
    {
        ArgumentNullException.ThrowIfNull(item);
        var location = ResolveLocation(actor, mode);
        var dropped = new DroppedItemEntity
        {
            ItemId = item.ItemId,
            SourceSpeciesId = actor.SourceSpeciesId,
            X = location.WorldX,
            Y = location.WorldY,
            DepthLevel = location.DepthLevel,
            IsActive = true
        };
        dropped.AttachItem(item);
        _droppedItems.Add(dropped);
        return dropped;
    }

    public DroppedItemEntity DropItemById(
        EntityId itemId,
        DropActorContext actor,
        DropPlacementMode mode = DropPlacementMode.ImmediatePoint)
    {
        var location = ResolveLocation(actor, mode);
        var dropped = new DroppedItemEntity
        {
            ItemId = itemId,
            SourceSpeciesId = actor.SourceSpeciesId,
            X = location.WorldX,
            Y = location.WorldY,
            DepthLevel = location.DepthLevel,
            IsActive = true
        };
        _droppedItems.Add(dropped);
        return dropped;
    }

    public ResourceChunkEntity DropResourceChunk(
        ResourceChunkEntity chunk,
        DropActorContext actor,
        DropPlacementMode mode = DropPlacementMode.ImmediatePoint)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        var location = ResolveLocation(actor, mode);
        chunk.X = location.WorldX;
        chunk.Y = location.WorldY;
        chunk.Z = location.DepthLevel;
        chunk.IsActive = true;
        _resourceChunks.Add(chunk);
        return chunk;
    }

    public PlacedObject DropBodyPart(
        BodyPartType partType,
        double mass,
        DefinitionId speciesId,
        DropActorContext actor,
        DropPlacementMode mode = DropPlacementMode.ImmediatePoint)
    {
        var location = ResolveLocation(actor, mode);
        var placed = new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            Category = PlacedObjectCategory.BodyPart,
            Location = PlacedLocationContext.Dungeon,
            Position = new LocalPosition(location.WorldX, location.WorldY, location.DepthLevel),
            DepthLevel = location.DepthLevel,
            DungeonIndex = location.DungeonIndex,
            Mass = (float)mass,
            DisplayName = $"Severed {partType}",
            IsActive = true,
            PartType = partType.ToString(),
            SpeciesId = speciesId
        };
        _placedObjects.Add(placed);
        return placed;
    }
}
