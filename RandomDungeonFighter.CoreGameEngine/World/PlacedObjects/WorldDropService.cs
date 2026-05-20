using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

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
    string SourceSpeciesId,
    PlacedLocationContext Location = PlacedLocationContext.Dungeon,
    long WorldAbsZ = 0);

public readonly record struct DropLocation(
    float WorldX,
    float WorldY,
    int DepthLevel,
    int DungeonIndex);

/// <summary>
/// Shared drop pipeline for item/material/body-part world placement on a celestial body.
/// All persistent floor content is written to <see cref="PlacedObject"/> and resource chunk lists.
/// </summary>
public sealed class WorldDropService
{
    private readonly IList<ResourceChunkEntity> _resourceChunks;
    private readonly IList<PlacedObject> _placedObjects;
    private readonly Func<float, float, int, int, DropLocation>? _ballisticResolver;
    private readonly Func<float, float, int, int, (float X, float Y)>? _scatterAroundOrigin;

    public WorldDropService(
        IList<ResourceChunkEntity> resourceChunks,
        IList<PlacedObject> placedObjects,
        Func<float, float, int, int, DropLocation>? ballisticResolver = null,
        Func<float, float, int, int, (float X, float Y)>? scatterAroundOrigin = null)
    {
        _resourceChunks = resourceChunks ?? throw new ArgumentNullException(nameof(resourceChunks));
        _placedObjects = placedObjects ?? throw new ArgumentNullException(nameof(placedObjects));
        _ballisticResolver = ballisticResolver;
        _scatterAroundOrigin = scatterAroundOrigin;
    }

    public DropLocation ResolveLocation(DropActorContext actor, DropPlacementMode mode)
    {
        var worldX = actor.WorldX;
        var worldY = actor.WorldY;

        if (_scatterAroundOrigin is not null)
        {
            var scattered = _scatterAroundOrigin(worldX, worldY, actor.DepthLevel, actor.DungeonIndex);
            worldX = scattered.X;
            worldY = scattered.Y;
        }

        if (mode == DropPlacementMode.BallisticLanding && _ballisticResolver is not null)
            return _ballisticResolver(worldX, worldY, actor.DepthLevel, actor.DungeonIndex);

        return new DropLocation(worldX, worldY, actor.DepthLevel, actor.DungeonIndex);
    }

    public PlacedObject DropItem(
        ItemInstance item,
        DropActorContext actor,
        DropPlacementMode mode = DropPlacementMode.ImmediatePoint)
    {
        ArgumentNullException.ThrowIfNull(item);
        return DropItemById(item.ItemId, actor, mode, ResolveDisplayName(item));
    }

    public PlacedObject DropItemById(
        EntityId itemId,
        DropActorContext actor,
        DropPlacementMode mode = DropPlacementMode.ImmediatePoint,
        string? displayName = null)
    {
        var location = ResolveLocation(actor, mode);
        var placed = CreateItemPlacedObject(
            itemId,
            location,
            actor,
            displayName ?? "item");
        _placedObjects.Add(placed);
        return placed;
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
        chunk.Z = actor.WorldAbsZ;
        chunk.IsActive = true;
        _resourceChunks.Add(chunk);
        return chunk;
    }

    public PlacedObject DropBodyPart(
        BodyPartType partType,
        double mass,
        DefinitionId speciesId,
        DefinitionId primaryMaterialId,
        DropActorContext actor,
        DropPlacementMode mode = DropPlacementMode.ImmediatePoint)
    {
        var location = ResolveLocation(actor, mode);
        var placed = new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            Category = PlacedObjectCategory.BodyPart,
            Location = actor.Location,
            Position = new LocalPosition(location.WorldX, location.WorldY, location.DepthLevel),
            DepthLevel = location.DepthLevel,
            DungeonIndex = location.DungeonIndex,
            Mass = (float)mass,
            DisplayName = $"Severed {partType}",
            IsActive = true,
            PartType = partType.ToString(),
            SpeciesId = speciesId,
            MaterialId = primaryMaterialId
        };
        _placedObjects.Add(placed);
        return placed;
    }

    /// <summary>
    /// Places a finalized salvage item (e.g. detached weapon part) on the floor.
    /// </summary>
    public PlacedObject DropSalvageItem(
        ItemInstance salvageItem,
        DropActorContext actor,
        DropPlacementMode mode = DropPlacementMode.ImmediatePoint)
    {
        ArgumentNullException.ThrowIfNull(salvageItem);
        var location = ResolveLocation(actor, mode);
        var placed = CreateItemPlacedObject(
            salvageItem.ItemId,
            location,
            actor,
            string.IsNullOrWhiteSpace(salvageItem.Name) ? "Salvaged Part" : salvageItem.Name);
        placed.Category = PlacedObjectCategory.Debris | PlacedObjectCategory.Item;
        _placedObjects.Add(placed);
        return placed;
    }

    private static PlacedObject CreateItemPlacedObject(
        EntityId itemId,
        DropLocation location,
        DropActorContext actor,
        string displayName) =>
        new()
        {
            ObjectId = Guid.NewGuid(),
            Category = PlacedObjectCategory.Item,
            Location = actor.Location,
            Position = new LocalPosition(location.WorldX, location.WorldY, location.DepthLevel),
            DepthLevel = location.DepthLevel,
            DungeonIndex = location.DungeonIndex,
            DisplayName = displayName,
            IsActive = true,
            LinkedItemId = itemId
        };

    private static string ResolveDisplayName(ItemInstance item) =>
        string.IsNullOrWhiteSpace(item.Name) ? "item" : item.Name;
}
