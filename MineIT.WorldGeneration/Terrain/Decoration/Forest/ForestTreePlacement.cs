using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;

public static class ForestTreePlacement
{
    private const int ForestTreeDomainSalt = 0x466F7265;

    public static bool ChunkMayContainForest(IReadOnlyList<SurfaceVertexSample> samples)
    {
        foreach (var vertex in samples)
        {
            if (IsForestOrSlopeForestCandidate(vertex.SurfaceSample))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Chunk mesh vertices sample with slope disabled for performance, so saturated temperate
    /// hills often classify as wetland at vertices but forest once real slope is applied.
    /// </summary>
    internal static bool IsForestOrSlopeForestCandidate(SurfaceSample sample)
    {
        if (sample.Biome == SurfaceBiome.Forest)
            return true;

        if (IsExcludedLandform(sample.Landform))
            return false;

        if (sample.Biome == SurfaceBiome.Wetland)
            return true;

        if (sample.Biome == SurfaceBiome.Grassland)
            return true;

        if (sample.Landform is SurfaceLandform.Mountains && sample.TemperatureBand == TemperatureBand.Cold)
            return true;

        if (sample.Hydrosphere == SurfaceHydrosphere.River || (sample.CoastalRealm != CoastalRealm.None && sample.WaterBodyKind == SurfaceWaterBodyKind.Lake))
            return true;

        return sample.Biome == SurfaceBiome.BarrenRock
            && sample.MoistureBand == MoistureBand.Moderate
            && sample.TemperatureBand is not (TemperatureBand.Molten or TemperatureBand.ExtremeHot)
            && TemperatureBandMapper.SupportsForest(TemperatureBandMapper.ToGameplayCategory(sample.TemperatureBand));
    }

    public static IReadOnlyList<ForestTreeInstance> GenerateForChunk(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate chunkCoordinate,
        CubeSphereChunkAddressing chunkAddressing,
        IPlanetSurfaceSampler surfaceProvider,
        ForestTreeTuning? tuning = null,
        int generatorVersion = ProceduralSurfaceProvider.CurrentGeneratorVersion) =>
        GenerateForChunk(
            planet,
            chunkCoordinate,
            chunkData: null,
            chunkAddressing,
            surfaceProvider,
            tuning,
            generatorVersion);

    public static IReadOnlyList<ForestTreeInstance> GenerateForChunk(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate chunkCoordinate,
        SurfaceChunkData? chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        IPlanetSurfaceSampler surfaceProvider,
        ForestTreeTuning? tuning = null,
        int generatorVersion = ProceduralSurfaceProvider.CurrentGeneratorVersion)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(chunkAddressing);
        ArgumentNullException.ThrowIfNull(surfaceProvider);

        tuning ??= ForestTreeTuning.ResolveForPlanet(planet, chunkAddressing);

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

        var trees = new List<ForestTreeInstance>();
        for (var cellZ = minCellZ; cellZ <= maxCellZ; cellZ++)
        {
            for (var cellX = minCellX; cellX <= maxCellX; cellX++)
            {
                var centerX = ((cellX + 0.5d) * tuning.CellSizeMeters) - halfEdge;
                var centerZ = ((cellZ + 0.5d) * tuning.CellSizeMeters) - halfEdge;
                if (!IsCellOwnedByChunk(
                        chunkCoordinate,
                        chunkAddressing,
                        cellX,
                        cellZ,
                        halfEdge,
                        tuning.CellSizeMeters,
                        planet.RadiusMeters))
                {
                    continue;
                }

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

                if (TryCreateTree(
                        planet,
                        chunkCoordinate,
                        chunkData,
                        chunkAddressing,
                        cellX,
                        cellZ,
                        halfEdge,
                        surfaceProvider,
                        tuning,
                        planet.Terrain.Seed,
                        generatorVersion,
                        out var tree))
                {
                    trees.Add(tree);
                }
            }
        }

        return trees;
    }

    private static bool TryCreateTree(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate chunkCoordinate,
        SurfaceChunkData? chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        int cellX,
        int cellZ,
        double halfEdge,
        IPlanetSurfaceSampler surfaceProvider,
        ForestTreeTuning tuning,
        int terrainSeed,
        int generatorVersion,
        out ForestTreeInstance tree)
    {
        tree = default;

        var seed = ComputeCellSeed(terrainSeed, generatorVersion, chunkCoordinate.FaceId, cellX, cellZ);
        var occupancyRoll = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);

        if (tuning.EnableMacroClearings)
        {
            var clearingRoll = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
            if (clearingRoll < tuning.MacroClearingThreshold)
                return false;
        }

        var cellMinX = (cellX * tuning.CellSizeMeters) - halfEdge;
        var cellMinZ = (cellZ * tuning.CellSizeMeters) - halfEdge;
        var positionInset = Math.Min(tuning.JitterMeters, tuning.CellSizeMeters * 0.10d);
        var placementSpan = tuning.CellSizeMeters - (positionInset * 2d);
        if (placementSpan <= 0d)
            return false;

        var localX = cellMinX + positionInset + (SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) * placementSpan);
        var localZ = cellMinZ + positionInset + (SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) * placementSpan);
        if (!IsPlacementPositionOwnedByChunk(
                chunkCoordinate,
                chunkAddressing,
                chunkCoordinate.FaceId,
                localX,
                localZ,
                planet.RadiusMeters))
            return false;

        var local = new SurfaceFeatureLocalCoordinates(chunkCoordinate.FaceId, localX, localZ);
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);

        SurfaceSample sample;
        Vector3D? chunkLocalBase = null;
        if (chunkData is not null)
        {
            var useProceduralFallback = ChunkSurfaceSampleInterpolator.HasForestEligibilityBoundary(
                chunkData,
                chunkAddressing,
                chunkCoordinate,
                localX,
                localZ,
                planet.RadiusMeters);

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

            var meshWorldPosition = ChunkSurfaceSampleInterpolator.InterpolateWorldPosition(
                chunkData,
                chunkAddressing,
                chunkCoordinate,
                localX,
                localZ,
                planet.RadiusMeters);
            chunkLocalBase = ChunkSurfaceSampleInterpolator.InterpolateChunkLocalPosition(
                chunkData,
                chunkAddressing,
                chunkCoordinate,
                localX,
                localZ,
                planet.RadiusMeters);
            address = ChunkSurfaceSampleInterpolator.AddressFromMeshWorldPosition(meshWorldPosition, planet.RadiusMeters);
            if (chunkAddressing.ToChunkCoordinate(address) != chunkCoordinate)
                return false;

            sample = sample with { HeightMeters = address.ElevationMeters };
        }
        else
        {
            sample = surfaceProvider.Sample(new SurfaceSampleRequest(planet.PlanetId, address, IncludeSlope: false));
            address = address with { ElevationMeters = sample.HeightMeters };
        }

        if (!PassesPlacementGates(sample, tuning, out var strength))
            return false;

        var subtype = ForestSubtypeClassifier.Classify(new ForestSubtypeClassificationRequest(
            sample,
            terrainSeed,
            chunkCoordinate.FaceId,
            ForestSubtypeClassifier.ToRegionBlock(cellX),
            ForestSubtypeClassifier.ToRegionBlock(cellZ)));
        var subtypeProfile = ForestSubtypeCatalog.Get(subtype);

        // Phase 2: Forest Density Noise (Organic Clustering)
        // We use a wavelength of ~2500m for sprawling clusters
        var densityNoise = MineIT.WorldGeneration.Terrain.Height.TerrainNoiseSampler.SampleFractalGradientNoise(
            MineIT.WorldGeneration.Coordinates.CubeSphere.CubeSphereProjection.ToUnitSphere(address), 
            planet.RadiusMeters, 2500d, 2, 0.5d, 2.0d, terrainSeed + 1234);
        var normalizedNoise = Math.Clamp((densityNoise + 0.8d) * 0.6d, 0d, 1d); // Roughly map noise to 0..1

        var targetOccupancy = subtypeProfile.TargetOccupancy * normalizedNoise;

        // Phase 1/2: Subtype switching based on density cores and edges
        if (subtype == ForestSubtype.DenseTropicalJungle && normalizedNoise > 0.8d)
        {
            // In the deepest cores of the jungle, occasionally spawn Understory instead of a giant
            if (SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) > 0.65d)
            {
                subtype = ForestSubtype.JungleUnderstory;
                subtypeProfile = ForestSubtypeCatalog.Get(subtype);
            }
        }
        else if (normalizedNoise < 0.25d && subtypeProfile.TargetOccupancy > 0.5d)
        {
            // At the sparse edges of dense forests, spawn thickets / regrowth
            subtype = ForestSubtype.DenseThicket;
            subtypeProfile = ForestSubtypeCatalog.Get(subtype);
        }

        // Apply occupancy check AFTER we know our exact subtype and local density noise
        if (occupancyRoll > targetOccupancy)
            return false;

        if (tuning.UseStrengthScaledOccupancy && occupancyRoll > strength * targetOccupancy)
            return false;
        var morphology = ForestTreeMorphologySampler.Sample(ref seed, subtypeProfile, strength);
        tree = new ForestTreeInstance(
            address,
            morphology.TrunkHeightMeters,
            morphology.TrunkRadiusMeters,
            morphology.CrownRadiusMeters,
            morphology.CrownHeightMeters,
            chunkData is not null ? chunkLocalBase : null,
            cellX,
            cellZ,
            morphology.YawRadians,
            subtype);
        return true;
    }

    internal static bool IsCellOwnedByChunk(
        CubeSphereChunkCoordinate chunkCoordinate,
        CubeSphereChunkAddressing chunkAddressing,
        int cellX,
        int cellZ,
        double halfEdge,
        double cellSizeMeters,
        double planetRadiusMeters)
    {
        var centerX = ((cellX + 0.5d) * cellSizeMeters) - halfEdge;
        var centerZ = ((cellZ + 0.5d) * cellSizeMeters) - halfEdge;
        var centerAddress = SurfaceFeatureLocalCoordinatesConverter.ToAddress(
            new SurfaceFeatureLocalCoordinates(chunkCoordinate.FaceId, centerX, centerZ),
            planetRadiusMeters,
            elevationMeters: 0d);
        var ownerChunk = chunkAddressing.ToChunkCoordinate(centerAddress);
        return ownerChunk == chunkCoordinate;
    }

    private static bool IsPlacementPositionOwnedByChunk(
        CubeSphereChunkCoordinate chunkCoordinate,
        CubeSphereChunkAddressing chunkAddressing,
        CubeSphereFaceId faceId,
        double localXMeters,
        double localZMeters,
        double planetRadiusMeters)
    {
        var placementAddress = SurfaceFeatureLocalCoordinatesConverter.ToAddress(
            new SurfaceFeatureLocalCoordinates(faceId, localXMeters, localZMeters),
            planetRadiusMeters,
            elevationMeters: 0d);
        return chunkAddressing.ToChunkCoordinate(placementAddress) == chunkCoordinate;
    }

    internal static bool IsCellCenterInsidePlacementInset(
        double centerX,
        double centerZ,
        double minLocalX,
        double maxLocalX,
        double minLocalZ,
        double maxLocalZ,
        double jitterMeters)
    {
        var inset = jitterMeters * 2d;
        return centerX >= minLocalX + inset
            && centerX < maxLocalX - inset
            && centerZ >= minLocalZ + inset
            && centerZ < maxLocalZ - inset;
    }

    public static bool PassesPlacementGates(
        SurfaceSample sample,
        ForestTreeTuning tuning,
        out double strength)
    {
        strength = ClimateBiomeBlendStrength.Resolve(sample.Landform, sample.Biome);

        // General Exclusions
        if (sample.Slope > tuning.MaxForestSlope) return false;
        if (sample.WaterDepthMeters > 1.5d) return false;
        if (sample.Biome is SurfaceBiome.IceField or SurfaceBiome.SnowPlain or SurfaceBiome.VolcanicRock or SurfaceBiome.LavaPlain or SurfaceBiome.AshPlain or SurfaceBiome.ToxicWasteland or SurfaceBiome.BarrenRock)
            return false;
        if (TemperatureElevationLapse.IsAtOrAboveOrographicSnowline(sample.RegionalTemperatureC, sample.TemperatureC))
            return false;
        if (IsExcludedLandform(sample.Landform)) return false;

        // Standard Forest Biome
        if (sample.Biome == SurfaceBiome.Forest)
        {
            return strength >= tuning.MinForestStrength;
        }

        // Scenario A: Grassland Hills & Savannas
        if (sample.Biome == SurfaceBiome.Grassland)
        {
            if (sample.Moisture > 0.25d && sample.Landform is SurfaceLandform.Hills or SurfaceLandform.Plains or SurfaceLandform.Mountains)
            {
                double targetOccupancy = Math.Clamp(sample.Moisture * 0.4d, 0.05d, 0.20d);
                strength = targetOccupancy / tuning.MaxOccupancy;
                return true;
            }
        }

        // Scenario B: Riverbanks & Coastal Fringes
        if (sample.Hydrosphere == SurfaceHydrosphere.River || (sample.CoastalRealm != CoastalRealm.None && sample.WaterBodyKind == SurfaceWaterBodyKind.Lake))
        {
            strength = 0.40d / tuning.MaxOccupancy;
            return true;
        }

        // Scenario C: Wetlands & Swamps
        if (sample.Biome == SurfaceBiome.Wetland && sample.TemperatureBand != TemperatureBand.Cold)
        {
            strength = 0.35d / tuning.MaxOccupancy;
            return true;
        }

        // Scenario D: Alpine Timberline
        if (sample.Landform is SurfaceLandform.Mountains && sample.TemperatureBand == TemperatureBand.Cold && sample.Slope <= 0.30d)
        {
            strength = 0.15d / tuning.MaxOccupancy;
            return true;
        }

        return false;
    }

    private static bool IsExcludedLandform(SurfaceLandform landform) =>
        landform is SurfaceLandform.Ocean or SurfaceLandform.Lake or SurfaceLandform.Coast;

    internal static int ComputeCellSeed(
        int terrainSeed,
        int generatorVersion,
        CubeSphereFaceId face,
        int cellX,
        int cellZ)
    {
        unchecked
        {
            var hash = terrainSeed;
            hash = (hash * 397) ^ generatorVersion;
            hash = (hash * 397) ^ (int)face;
            hash = (hash * 397) ^ cellX;
            hash = (hash * 397) ^ cellZ;
            hash = (hash * 397) ^ ForestTreeDomainSalt;
            return hash;
        }
    }
}
