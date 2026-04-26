using System;
using System.Collections.Generic;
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

