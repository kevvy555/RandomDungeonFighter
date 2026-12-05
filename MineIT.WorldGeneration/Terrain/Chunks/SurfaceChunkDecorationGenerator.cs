using System;
using System.Collections.Generic;
using System.Threading;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Decoration.Forest;
using MineIT.WorldGeneration.Terrain.Decoration.Rocks;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Terrain.Chunks;

public static class SurfaceChunkDecorationGenerator
{
    public static DecorationChunkResult GenerateDecorationsForChunk(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate coordinate,
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        IPlanetSurfaceSampler surfaceProvider,
        bool enableForestTrees,
        bool enableSurfaceRocks,
        CancellationToken cancellationToken = default, SurfaceRockTuning? rockTuning = null)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(chunkData);
        ArgumentNullException.ThrowIfNull(chunkAddressing);
        ArgumentNullException.ThrowIfNull(surfaceProvider);

        cancellationToken.ThrowIfCancellationRequested();

        var trees = Array.Empty<ForestTreeInstance>() as IReadOnlyList<ForestTreeInstance>;
        var rocks = Array.Empty<SurfaceRockInstance>() as IReadOnlyList<SurfaceRockInstance>;

        // Tree occupancy is part of the rock population, not a rendering preference.
        var needsTreeOccupancy = enableSurfaceRocks && planet.ResolvedFeatureFlags.EnableDecorationForestVegetation;
        if ((enableForestTrees || needsTreeOccupancy) && ForestTreePlacement.ChunkMayContainForest(chunkData.Samples))
        {
            trees = ForestTreePlacement.GenerateForChunk(
                planet,
                coordinate,
                chunkData,
                chunkAddressing,
                surfaceProvider);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (enableSurfaceRocks && SurfaceRockPlacement.ChunkMayContainSurfaceRocks(chunkData.Samples))
        {
            var tuning = rockTuning ?? SurfaceRockTuning.ResolveForChunk(chunkAddressing);
            rocks = SurfaceRockPlacement.GenerateForChunk(
                planet,
                coordinate,
                chunkData,
                chunkAddressing,
                surfaceProvider,
                trees, // Pass trees for cell exclusion
                tuning);
        }

        return new DecorationChunkResult(enableForestTrees ? trees : Array.Empty<ForestTreeInstance>(), rocks);
    }

    /// <summary>
    /// Backward-compatible wrapper that only returns forest trees.
    /// </summary>
    public static IReadOnlyList<ForestTreeInstance> GenerateForChunk(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate coordinate,
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        IPlanetSurfaceSampler surfaceProvider,
        CancellationToken cancellationToken = default)
    {
        return GenerateDecorationsForChunk(
            planet,
            coordinate,
            chunkData,
            chunkAddressing,
            surfaceProvider,
            enableForestTrees: true,
            enableSurfaceRocks: false,
            cancellationToken).Vegetation;
    }
}
