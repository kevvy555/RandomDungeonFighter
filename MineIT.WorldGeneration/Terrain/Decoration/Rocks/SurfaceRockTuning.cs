using System;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Features.Shared;

namespace MineIT.WorldGeneration.Terrain.Decoration.Rocks;

public sealed record SurfaceRockTuning
{
    public const double TargetCellsPerChunkEdge = 42d;
    public const int MaxInstancesPerChunk = 128;
    // Match normal surface mesh sampling for harvest bootstrap and rendered rocks.
    public const int CanonicalSampleResolution = 24;
    public const double MinCellSizeMeters = 8d;
    public const double MaxCellSizeMeters = 16d;

    public double CellSizeMeters { get; init; } = 12d;
    public double JitterMeters { get; init; } = 2.5d;
    public double MaxRockSlope { get; init; } = 0.85d;
    public double OutcropMinSlopeBias { get; init; } = 0.12d;
    public double FieldMaxSlopeBias { get; init; } = 0.25d;

    public double NoisePatchWavelengthMeters { get; init; } = 200d;
    public double ClusterChanceMultiplier { get; init; } = 1d;

    public static SurfaceRockTuning Default { get; } = new();

    public static SurfaceRockTuning ResolveForChunk(CubeSphereChunkAddressing chunkAddressing)
    {
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(chunkAddressing.PlanetRadiusMeters);
        var chunkWidthMeters = (2d / chunkAddressing.TilesPerFaceEdge) * halfEdge;
        var cellSize = Math.Clamp(
            chunkWidthMeters / TargetCellsPerChunkEdge,
            MinCellSizeMeters,
            MaxCellSizeMeters);
        return Default with { CellSizeMeters = cellSize };
    }
}
