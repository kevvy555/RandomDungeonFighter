using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.Godot.GraphicsEngine.Rendering.Water;

/// <summary>
/// CPU-side water topology for one chunk. Sections remain partitioned by authoritative body
/// identity even when compatible sections are later batched into one material draw.
/// </summary>
public sealed record SurfaceWaterMeshPlan(IReadOnlyList<SurfaceWaterMeshSection> Sections)
{
    public static SurfaceWaterMeshPlan Empty { get; } = new([]);

    public bool IsEmpty => Sections.Count == 0;

    public IReadOnlyList<SurfaceWaterMaterialKey> MaterialKeys => Sections
        .Select(section => section.MaterialKey)
        .Distinct()
        .OrderBy(key => key.WaterBodyKind)
        .ThenBy(key => key.LiquidKind)
        .ToArray();
}

public sealed record SurfaceWaterMeshSection(
    SurfaceWaterBodyId BodyId,
    SurfaceWaterMaterialKey MaterialKey,
    double WaterLevelMeters,
    IReadOnlyList<SurfaceWaterVertex> Vertices,
    IReadOnlyList<int> Indices);
