using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// A persistent blood splatter left on the floor at the site of a combat hit.
/// Rendered as procedural pixels coloured by <see cref="BloodColorPacked"/> and fades out over its lifetime.
/// </summary>
public sealed class BloodSplatter
{
    /// <summary>Absolute world X position (tiles).</summary>
    public float X { get; init; }

    /// <summary>Absolute world Y position (tiles).</summary>
    public float Y { get; init; }

    /// <summary>Dungeon depth level where the splatter exists.</summary>
    public int DepthLevel { get; init; }

    /// <summary>Dungeon index where the splatter exists (for multi-dungeon isolation).</summary>
    public int DungeonIndex { get; init; }

    /// <summary>Number of blood pixels to draw (scales with hit severity).</summary>
    public int SplatCount { get; init; } = 8;

    /// <summary>Deterministic seed for procedural pixel placement.</summary>
    public int Seed { get; init; }

    /// <summary>Time remaining before the splatter fades out completely (seconds).</summary>
    public float TimeRemaining { get; set; } = 8f;

    /// <summary>Total lifetime at creation (for computing fade alpha).</summary>
    public float TotalLifetime { get; init; } = 8f;

    /// <summary>
    /// Packed RGBA blood colour (0xRRGGBBAA). Default red (0xFF0000FF).
    /// Allows species-specific blood colours (e.g. green for orcs).
    /// </summary>
    public uint BloodColorPacked { get; init; } = 0xFF0000FF;
}

/// <summary>
/// A weapon or item dropped on the ground when a monster dies (spec 2.18).
/// Exists as a separate world entity from the corpse.
/// </summary>
public sealed class DroppedItemEntity : WorldEntity
{
    private int _physicalDepthLevel;
    public bool UsesPhysicalPosition { get; private set; }
    public int DungeonIndex { get; set; }
    /// <summary>Logical depth, independent of local Z in the physical world.</summary>
    public int DepthLevel
    {
        get => UsesPhysicalPosition ? _physicalDepthLevel : (int)Z;
        set { if (UsesPhysicalPosition) _physicalDepthLevel = value; else Z = value; }
    }

    public void SetPhysicalLocation(SpatialCoordinate position,int level,int dungeon,int size)
    {
        Position = SpatialCoordinateMath.Normalize(position,size);
        RestorePhysicalLevel(level,dungeon);
    }

    internal void RestorePhysicalLevel(int level,int dungeon)
    {
        UsesPhysicalPosition = true;
        _physicalDepthLevel = level;
        DungeonIndex = dungeon;
    }

    /// <summary>The item ID referencing the weapon in ItemStorageService.</summary>
    public EntityId ItemId { get; set; }

    /// <summary>Species of the monster that dropped this item.</summary>
    public string SourceSpeciesId { get; set; } = "";
}
