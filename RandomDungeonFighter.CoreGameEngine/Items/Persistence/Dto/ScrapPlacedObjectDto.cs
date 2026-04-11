using System;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

/// <summary>
/// Persistence DTO for non-item scrap debris placed in the world.
/// Represents lightweight remnants (e.g. shattered wood, bent metal)
/// that are not full item instances.
/// </summary>
public sealed class ScrapPlacedObjectDto
{
    /// <summary>Unique identifier for this placed scrap object.</summary>
    public Guid ObjectId { get; set; }

    /// <summary>Material definition key from which this scrap originated.</summary>
    public string MaterialId { get; set; } = string.Empty;

    /// <summary>Mass of the scrap remnant in kg.</summary>
    public double Mass { get; set; }

    /// <summary>Game-time in seconds at which this scrap was created.</summary>
    public double GameSecondsCreated { get; set; }

    /// <summary>Tile-space X position within the current segment.</summary>
    public float PositionX { get; set; }

    /// <summary>Tile-space Y position within the current segment.</summary>
    public float PositionY { get; set; }

    /// <summary>Vertical depth layer within a dungeon floor.</summary>
    public int DepthLevel { get; set; }

    /// <summary>Index of the dungeon this scrap belongs to.</summary>
    public int DungeonIndex { get; set; }
}
