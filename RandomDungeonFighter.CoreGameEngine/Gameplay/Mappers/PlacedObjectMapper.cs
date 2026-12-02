using System;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;

/// <summary>
/// Maps between <see cref="PlacedObject"/> domain instances and
/// <see cref="PlacedObjectDto"/> persistence DTOs.
/// </summary>
public static class PlacedObjectMapper
{
    /// <summary>
    /// Converts a runtime <see cref="PlacedObject"/> to its serialisable DTO.
    /// </summary>
    public static PlacedObjectDto Serialize(PlacedObject placed)
    {
        ArgumentNullException.ThrowIfNull(placed);
        placed.DetachedAnatomy?.Validate();

        return new PlacedObjectDto
        {
            ObjectId = placed.ObjectId,
            Category = (int)placed.Category,
            Location = (int)placed.Location,
            PositionX = placed.Position.X,
            PositionY = placed.Position.Y,
            SegmentX = placed.PhysicalPosition?.Segment.SegX,
            SegmentY = placed.PhysicalPosition?.Segment.SegY,
            SegmentZ = placed.PhysicalPosition?.Segment.SegZ,
            LocalX = placed.PhysicalPosition?.Local.X ?? 0,
            LocalY = placed.PhysicalPosition?.Local.Y ?? 0,
            LocalZ = placed.PhysicalPosition?.Local.Z ?? 0,
            PhysicalWidth = placed.PhysicalWidth, PhysicalHeight = placed.PhysicalHeight, PhysicalDepth = placed.PhysicalDepth,
            DetachedAnatomy = placed.DetachedAnatomy,
            DepthLevel = placed.DepthLevel,
            DungeonIndex = placed.DungeonIndex,
            Mass = placed.Mass,
            VisualScale = placed.VisualScale,
            DisplayName = placed.DisplayName,
            IsActive = placed.IsActive,
            IsScrap = placed.IsScrap,
            IsDeferredContent = placed.IsDeferredContent,
            DeferredContentTypeKey = placed.DeferredContentTypeKey,
            GameSecondsCreated = placed.GameSecondsCreated,
            PhysicalLifecycleState = (int)placed.PhysicalLifecycleState,
            MaterialId = placed.MaterialId.Value,
            PartType = placed.PartType,
            SpeciesId = placed.SpeciesId.Value,
            LinkedItemId = placed.LinkedItemId.Value,
            LinkedContainerId = placed.LinkedContainerId.Value,
        };
    }

    /// <summary>
    /// Reconstitutes a <see cref="PlacedObject"/> from a serialised DTO.
    /// </summary>
    public static PlacedObject Deserialize(PlacedObjectDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        dto.DetachedAnatomy?.Validate();

        return new PlacedObject
        {
            ObjectId = dto.ObjectId,
            Category = (PlacedObjectCategory)dto.Category,
            Location = (PlacedLocationContext)dto.Location,
            Position = new LocalPosition(dto.PositionX, dto.PositionY, 0f),
            PhysicalPosition = dto.SegmentX is { } x && dto.SegmentY is { } y && dto.SegmentZ is { } z
                ? new SpatialCoordinate(x,y,z,dto.LocalX,dto.LocalY,dto.LocalZ) : null,
            PhysicalWidth = dto.PhysicalWidth, PhysicalHeight = dto.PhysicalHeight, PhysicalDepth = dto.PhysicalDepth,
            DetachedAnatomy = dto.DetachedAnatomy,
            DepthLevel = dto.DepthLevel,
            DungeonIndex = dto.DungeonIndex,
            Mass = dto.Mass,
            VisualScale = dto.VisualScale,
            DisplayName = dto.DisplayName,
            IsActive = dto.IsActive,
            IsScrap = dto.IsScrap,
            IsDeferredContent = dto.IsDeferredContent,
            DeferredContentTypeKey = dto.DeferredContentTypeKey,
            GameSecondsCreated = dto.GameSecondsCreated,
            PhysicalLifecycleState = (LifecycleState)dto.PhysicalLifecycleState,
            MaterialId = new DefinitionId(dto.MaterialId),
            PartType = dto.PartType,
            SpeciesId = new DefinitionId(dto.SpeciesId),
            LinkedItemId = new EntityId(dto.LinkedItemId),
            LinkedContainerId = new EntityId(dto.LinkedContainerId),
        };
    }
}
