using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// State for a single expanding blood pool beneath a severed limb.
/// The pool grows as blood drains from the limb, elongating in the room's flow direction.
/// </summary>
internal sealed class BloodPoolEffect
{
    /// <summary>Links to the <see cref="CoreGameEngine.WorldObjects.PlacedObject.ObjectId"/>.</summary>
    public Guid LimbObjectId { get; init; }

    /// <summary>World-space X position of the pool centre (tiles). Shifts on merge.</summary>
    public float WorldX { get; set; }

    /// <summary>World-space Y position of the pool centre (tiles). Shifts on merge.</summary>
    public float WorldY { get; set; }

    /// <summary>Dungeon depth level.</summary>
    public int DepthLevel { get; init; }

    /// <summary>Dungeon index.</summary>
    public int DungeonIndex { get; init; }

    /// <summary>Unit-length flow direction X.</summary>
    public float FlowDirX { get; init; }

    /// <summary>Unit-length flow direction Y.</summary>
    public float FlowDirY { get; init; }

    /// <summary>Packed RGBA blood colour (0xRRGGBBAA).</summary>
    public uint BloodColorPacked { get; init; } = 0xFF0000FF;

    /// <summary>Total blood this pool was seeded with (litres). Grows on merge.</summary>
    public double InitialBloodLitres { get; set; }

    /// <summary>Cumulative blood drained into the pool so far (litres).</summary>
    public double TotalDrainedLitres { get; set; }

    /// <summary>
    /// Base radius in world-space (tiles) growing proportional to <c>sqrt(TotalDrainedLitres)</c>.
    /// </summary>
    public float CurrentRadiusTiles { get; set; }

    /// <summary>
    /// How far the leading edge has extended beyond <see cref="CurrentRadiusTiles"/>
    /// in the flow direction (tiles). Grows at roughly 2x the perpendicular rate.
    /// </summary>
    public float FlowExtensionTiles { get; set; }

    /// <summary>True when the drain has finished and the pool has reached its final size.</summary>
    public bool IsDrainComplete { get; set; }

    /// <summary>Deterministic seed for procedural irregularity in the pool shape.</summary>
    public int ShapeSeed { get; init; }

    /// <summary>
    /// Maximum radius this pool can reach (tiles), recomputed on merge from
    /// combined <see cref="InitialBloodLitres"/>.
    /// </summary>
    public float MaxRadiusTiles { get; set; }
}
