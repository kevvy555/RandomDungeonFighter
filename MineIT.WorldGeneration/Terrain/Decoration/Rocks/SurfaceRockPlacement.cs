using System;
using System.Collections.Generic;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Chunks;
using MineIT.WorldGeneration.Terrain.Decoration.Forest;
using MineIT.WorldGeneration.Terrain.Decoration.Interpolation;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Sampling;
using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Terrain.Decoration.Rocks;

public static class SurfaceRockPlacement
{
    private const int RockDomainSalt = 735281;

    public static bool ChunkMayContainSurfaceRocks(IReadOnlyList<SurfaceVertexSample> samples)
    {
        for (var i = 0; i < samples.Count; i++)
        {
            if (!samples[i].SurfaceSample.IsBelowSeaLevel)
            {
                return true;
            }
        }
        return false;
    }

    public static IReadOnlyList<SurfaceRockInstance> GenerateForChunk(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate chunkCoordinate,
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        IPlanetSurfaceSampler surfaceProvider,
        IReadOnlyList<ForestTreeInstance>? forestTrees,
        SurfaceRockTuning tuning)
    {
        var bounds = chunkAddressing.GetChunkUvBounds(chunkCoordinate);
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planet.RadiusMeters);
        var minLocalX = bounds.MinU * halfEdge;
        var maxLocalX = bounds.MaxU * halfEdge;
        var minLocalZ = bounds.MinV * halfEdge;
        var maxLocalZ = bounds.MaxV * halfEdge;

        var minCellX = (int)Math.Floor((minLocalX + halfEdge) / tuning.CellSizeMeters);
        var maxCellX = (int)Math.Floor((maxLocalX + halfEdge) / tuning.CellSizeMeters);
        var minCellZ = (int)Math.Floor((minLocalZ + halfEdge) / tuning.CellSizeMeters);
        var maxCellZ = (int)Math.Floor((maxLocalZ + halfEdge) / tuning.CellSizeMeters);

        var instances = new List<SurfaceRockInstance>();
        var decorative = new List<SurfaceRockInstance>();
        var terrainSeed = planet.PlanetSeed;
        var generatorVersion = 1; // Used in forest generation too

        // Build a set of cells claimed by trees
        var treeCells = new HashSet<(int X, int Z)>();
        if (forestTrees is not null)
        {
            foreach (var tree in forestTrees)
                treeCells.Add((tree.PlacementCellX, tree.PlacementCellZ));
        }

        int checkedCells = 0;
        int inboundsCells = 0;

        for (var cellZ = minCellZ; cellZ <= maxCellZ; cellZ++)
        {
            for (var cellX = minCellX; cellX <= maxCellX; cellX++)
            {
                checkedCells++;
                // 1) Evaluate if rock could spawn here based on trees
                if (treeCells != null && treeCells.Contains((cellX, cellZ)))
                    continue;

                // 2) Fast bounding box rejection before evaluating noise
                var centerX = ((cellX + 0.5d) * tuning.CellSizeMeters) - halfEdge;
                var centerZ = ((cellZ + 0.5d) * tuning.CellSizeMeters) - halfEdge;
                if (!IsCellCenterInsidePlacementInset(
                        centerX,
                        centerZ,
                        minLocalX,
                        maxLocalX,
                        minLocalZ,
                        maxLocalZ,
                        tuning.JitterMeters))
                {
                    continue;
                }

                inboundsCells++;

                // 3) Slow evaluation of cell placement and bounds ownership
                if (TryPlaceInCell(
                        planet,
                        chunkCoordinate,
                        chunkData,
                        chunkAddressing,
                        cellX,
                        cellZ,
                        halfEdge,
                        surfaceProvider,
                        tuning,
                        terrainSeed,
                        generatorVersion,
                        out var rock))
                {
                    if (rock.IsDecorativeOnly) decorative.Add(rock);
                    else instances.Add(rock);
                }
            }
        }

        var canonical = LimitInstances(instances, terrainSeed, generatorVersion, chunkCoordinate.FaceId);
        // Never evict a collectible object to make room for visual fragments.
        return canonical.Concat(decorative.OrderByDescending(rock => rock.FormationPriority)
            .ThenBy(rock => unchecked((uint)ComputeCellSeed(terrainSeed ^ 0x15c783, generatorVersion,
                chunkCoordinate.FaceId, rock.PlacementCellX, rock.PlacementCellZ)))
            .Take(SurfaceRockTuning.MaxInstancesPerChunk - canonical.Count)).ToArray();
    }

    internal static IReadOnlyList<SurfaceRockInstance> LimitInstances(IReadOnlyList<SurfaceRockInstance> instances,
        int terrainSeed, int generatorVersion, CubeSphereFaceId face)
    {
        if (instances.Count <= SurfaceRockTuning.MaxInstancesPerChunk) return instances;
        // Use a separate stable rank to retain a distributed subset, not the first rows of a chunk.
        return instances.OrderBy(rock => unchecked((uint)ComputeCellSeed(terrainSeed ^ 0x41a7c95, generatorVersion,
                face, rock.PlacementCellX, rock.PlacementCellZ)))
            .ThenBy(rock => rock.PlacementCellZ).ThenBy(rock => rock.PlacementCellX)
            .Take(SurfaceRockTuning.MaxInstancesPerChunk)
            .OrderBy(rock => rock.PlacementCellZ).ThenBy(rock => rock.PlacementCellX).ToArray();
    }

    private static bool TryPlaceInCell(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate chunkCoordinate,
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        int cellX,
        int cellZ,
        double halfEdge,
        IPlanetSurfaceSampler surfaceProvider,
        SurfaceRockTuning tuning,
        int terrainSeed,
        int generatorVersion,
        out SurfaceRockInstance rock)
    {
        rock = default;

        var seed = ComputeCellSeed(terrainSeed, generatorVersion, chunkCoordinate.FaceId, cellX, cellZ);
        var occupancyRoll = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
        
        var cellMinX = (cellX * tuning.CellSizeMeters) - halfEdge;
        var cellMinZ = (cellZ * tuning.CellSizeMeters) - halfEdge;
        var positionInset = Math.Min(tuning.JitterMeters, tuning.CellSizeMeters * 0.10d);
        var placementSpan = tuning.CellSizeMeters - (positionInset * 2d);
        if (placementSpan <= 0d)
        {
            return false;
        }

        var localX = cellMinX + positionInset + (SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) * placementSpan);
        var localZ = cellMinZ + positionInset + (SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) * placementSpan);
        if (!IsPlacementPositionOwnedByChunk(
                chunkCoordinate,
                chunkAddressing,
                chunkCoordinate.FaceId,
                localX,
                localZ,
                planet.RadiusMeters))
        {
            return false;
        }

        var local = new SurfaceFeatureLocalCoordinates(chunkCoordinate.FaceId, localX, localZ);
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);

        // Evaluate Noise Distribution Patch
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        var noiseSeed = terrainSeed + RockDomainSalt + generatorVersion;
        var noise = TerrainNoiseSampler.SampleFractalGradientNoise(
            unitDirection, 
            planet.RadiusMeters, 
            tuning.NoisePatchWavelengthMeters, 
            octaves: 2, 
            persistence: 0.5, 
            lacunarity: 2.0, 
            noiseSeed);

        // Map noise (~-1..1) to (0..1)
        var normalizedNoise = (noise * 0.5d) + 0.5d;

        // Interpolate sample
        var useProceduralFallback = ChunkSurfaceSampleInterpolator.HasForestEligibilityBoundary(
            chunkData,
            chunkAddressing,
            chunkCoordinate,
            localX,
            localZ,
            planet.RadiusMeters);

        SurfaceSample sample;
        if (useProceduralFallback)
        {
            sample = surfaceProvider.Sample(new SurfaceSampleRequest(planet.PlanetId, address, IncludeSlope: false));
            var meshSlope = ChunkSurfaceSampleInterpolator.EstimateSlope(
                chunkData,
                chunkAddressing,
                chunkCoordinate,
                localX,
                localZ,
                planet.RadiusMeters);
            sample = sample with { Slope = meshSlope };
            sample = sample with
            {
                Biome = SurfaceBiomeClassifier.Classify(
                    SurfaceBiomeClassificationRequest.FromSample(planet, address, sample, sample.HeightMeters),
                    sample.Landform),
            };
        }
        else
        {
            sample = ChunkSurfaceSampleInterpolator.BuildPlacementSample(
                planet,
                chunkData,
                chunkAddressing,
                chunkCoordinate,
                localX,
                localZ,
                planet.RadiusMeters);
        }

        var chunkLocalBase = ChunkSurfaceSampleInterpolator.InterpolateChunkLocalPosition(
            chunkData,
            chunkAddressing,
            chunkCoordinate,
            localX,
            localZ,
            planet.RadiusMeters);

        if (sample.IsBelowSeaLevel)
        {
            return false;
        }

        if (sample.Slope > tuning.MaxRockSlope)
        {
            return false;
        }

        // Determine subtype
        var rockSubtype = RockSubtypeClassifier.Classify(sample, (ulong)seed);
        var profile = RockSubtypeCatalog.GetHarvestProfile(rockSubtype);
        var formation = RockFormationLayout.Sample(terrainSeed, chunkCoordinate.FaceId, cellX, cellZ,
            RockSubtypeCatalog.Get(rockSubtype), tuning.ClusterChanceMultiplier);

        // Check occupancy
        var targetOccupancy = profile.MaxDensity * normalizedNoise;
        var collectible = occupancyRoll <= targetOccupancy;
        if (!collectible && formation.Priority == 0) return false;

        // Check snowline for non-alpine rocks
        if (rockSubtype != RockSubtype.AlpineBoulder && TemperatureElevationLapse.IsAtOrAboveOrographicSnowline(sample.RegionalTemperatureC, sample.TemperatureC))
        {
            return false;
        }

        var morphology = RockMorphologySampler.Sample(ref seed, profile);

        rock = new SurfaceRockInstance(
            address,
            chunkLocalBase,
            collectible ? Math.Max(morphology.SizeMeters, formation.SizeMeters) : formation.SizeMeters,
            morphology.YawRadians,
            profile.EmbedFraction,
            cellX,
            cellZ,
            rockSubtype,
            profile.ShapeFamily,
            morphology.MeshVariant)
        {
            RecoverableSizeMeters = collectible ? morphology.SizeMeters : 0d,
            IsDecorativeOnly = !collectible,
            FormationPriority = formation.Priority,
        };

        return true;
    }

    internal static int ComputeCellSeed(int terrainSeed, int generatorVersion, CubeSphereFaceId faceId, int cellX, int cellZ)
    {
        // System.HashCode uses a process-randomized salt; world placement must survive process restart.
        unchecked
        {
            var h = terrainSeed;
            h = (h * 397) ^ generatorVersion;
            h = (h * 397) ^ (int)faceId;
            h = (h * 397) ^ cellX;
            h = (h * 397) ^ cellZ;
            h = (h * 397) ^ RockDomainSalt;
            uint x = (uint)h;
            x ^= x >> 16;
            x *= 0x85ebca6b;
            x ^= x >> 13;
            x *= 0xc2b2ae35;
            x ^= x >> 16;
            return (int)x;
        }
    }


    private static bool IsCellCenterInsidePlacementInset(
        double centerX,
        double centerZ,
        double minLocalX,
        double maxLocalX,
        double minLocalZ,
        double maxLocalZ,
        double insetMeters)
    {
        return centerX >= minLocalX - insetMeters &&
               centerX <= maxLocalX + insetMeters &&
               centerZ >= minLocalZ - insetMeters &&
               centerZ <= maxLocalZ + insetMeters;
    }

    private static bool IsPlacementPositionOwnedByChunk(
        CubeSphereChunkCoordinate chunkCoordinate,
        CubeSphereChunkAddressing addressing,
        CubeSphereFaceId faceId,
        double localX,
        double localZ,
        double radiusMeters)
    {
        var placementLocal = new SurfaceFeatureLocalCoordinates(faceId, localX, localZ);
        var placementAddress = SurfaceFeatureLocalCoordinatesConverter.ToAddress(placementLocal, radiusMeters);
        var placementChunk = addressing.ToChunkCoordinate(placementAddress);
        return placementChunk == chunkCoordinate;
    }
}
