using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Features.Shared;

public static class SurfaceFeatureLabelCollector
{
    private const int NoiseRegionLabelKindSalt = 0x4E5A;
    private const double ContinentalBasinMaskThreshold = TerrainTuning.BasinMaskBlendEnd;
    private const double DeepWaterDepthMeters = TerrainTuning.DeepWaterDepthMeters;

    /// <summary>
    /// One label per catalog mountain range for planet-wide debug views (overview tectonic relief).
    /// <see cref="GeneratedSurfaceFeatureLabel.FeatureId"/> is the 1-based catalog index.
    /// </summary>
    public static IReadOnlyList<GeneratedSurfaceFeatureLabel> CollectCatalogMountainLabels(PlanetDefinition planet)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var ranges = planet.ElevationCatalog.Mountains.GetAllMountainRanges();
        if (ranges.Count == 0)
            return [];

        var labels = new List<GeneratedSurfaceFeatureLabel>(ranges.Count);
        for (var index = 0; index < ranges.Count; index++)
        {
            labels.Add(new GeneratedSurfaceFeatureLabel(
                index + 1,
                "Mountain Range",
                ResolveMountainRangeAnchor(planet, ranges[index])));
        }

        return labels;
    }

    /// <summary>
    /// One label per catalog tectonic feature for the planet overview (tectonic relief mode):
    /// convergent mountain ranges, transform ridges, hotspot uplifts, divergent rift valleys,
    /// and transform cracks. <see cref="GeneratedSurfaceFeatureLabel.FeatureId"/> is a 1-based
    /// index within each kind so labels read "Rift Valley #1", "Transform Ridge #2", etc.
    /// </summary>
    public static IReadOnlyList<GeneratedSurfaceFeatureLabel> CollectCatalogOverviewFeatureLabels(PlanetDefinition planet)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var labels = new List<GeneratedSurfaceFeatureLabel>();

        var mountainRangeIndex = 0;
        var transformRidgeIndex = 0;
        var hotspotIndex = 0;
        foreach (var range in planet.ElevationCatalog.Mountains.GetAllMountainRanges())
        {
            var (kindLabel, featureId) = range.SourceKind switch
            {
                MountainRangeSourceKind.TransformRidge => ("Transform Ridge", ++transformRidgeIndex),
                MountainRangeSourceKind.Hotspot => ("Hotspot", ++hotspotIndex),
                _ => ("Mountain Range", ++mountainRangeIndex),
            };
            labels.Add(new GeneratedSurfaceFeatureLabel(
                featureId,
                kindLabel,
                ResolveMountainRangeAnchor(planet, range)));
        }

        var riftValleyIndex = 0;
        var transformCrackIndex = 0;
        foreach (var rift in planet.ElevationCatalog.Rifts.GetAllRiftValleys())
        {
            var (kindLabel, featureId) = rift.Kind switch
            {
                RiftValleyKind.TransformCrack => ("Transform Crack", ++transformCrackIndex),
                _ => ("Rift Valley", ++riftValleyIndex),
            };
            labels.Add(new GeneratedSurfaceFeatureLabel(
                featureId,
                kindLabel,
                ResolveRiftValleyAnchor(planet, rift)));
        }

        return labels;
    }

    public static int? TryResolveCatalogMountainId(
        IReadOnlyList<MountainRangeFeature> ranges,
        MountainRangeFeature feature)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        ArgumentNullException.ThrowIfNull(feature);

        for (var index = 0; index < ranges.Count; index++)
        {
            if (ranges[index].FeatureId == feature.FeatureId)
                return index + 1;
        }

        return null;
    }

    public static IReadOnlyList<GeneratedSurfaceFeatureLabel> CollectForLoadedChunks(
        PlanetDefinition planet,
        IPlanetSurfaceSampler surfaceProvider,
        IBasinFeatureProvider basins,
        IMountainRangeFeatureProvider mountains,
        CubeSphereChunkAddressing chunkAddressing,
        IReadOnlyCollection<CubeSphereChunkCoordinate> loadedChunks,
        SurfaceBiomeCalibratedThresholds? biomeThresholds = null,
        IReadOnlyCollection<CubeSphereChunkCoordinate>? chunksToScan = null)
    {
        if (loadedChunks.Count == 0)
            return [];

        var labels = new Dictionary<(string KindLabel, long FeatureId), GeneratedSurfaceFeatureLabel>();
        var processedNoiseRegions = new HashSet<(CubeSphereFaceId Face, int RegionX, int RegionZ)>();
        var resolvedThresholds = biomeThresholds ?? SurfaceBiomeThresholdCalibrator.Calibrate(planet);
        var noiseRegionGrid = new SurfaceFeatureRegionGrid(TerrainTuning.NoiseRegionLabelSizeMeters, planet.RadiusMeters);
        var loadedChunkSet = loadedChunks as ISet<CubeSphereChunkCoordinate> ?? loadedChunks.ToHashSet();
        var scanChunks = chunksToScan ?? loadedChunks;

        foreach (var chunk in scanChunks)
        {
            if (!loadedChunkSet.Contains(chunk))
                continue;
            var chunkCenter = chunkAddressing.GetChunkCenterAddress(chunk);
            var request = new SurfaceSampleRequest(planet.PlanetId, chunkCenter);
            var chunkLocal = SurfaceFeatureLocalCoordinatesConverter.FromAddress(chunkCenter, planet.RadiusMeters);

            foreach (var basin in basins.GetNearbyBasins(request))
            {
                if (basin.Face != chunkLocal.Face)
                    continue;

                var evaluation = BasinFeatureEvaluator.Evaluate(
                    basin,
                    chunkLocal.LocalXMeters,
                    chunkLocal.LocalZMeters);
                if (evaluation.Strength <= 0.2d)
                    continue;

                AddBasinLabel(planet, surfaceProvider, labels, basin);
            }

            foreach (var range in mountains.GetNearbyMountainRanges(request))
            {
                if (range.Face != chunkLocal.Face)
                    continue;

                if (!ChunkIntersectsMountainRange(chunk, chunkAddressing, planet.RadiusMeters, range))
                    continue;

                AddLabel(labels, range.FeatureId, "Mountain Range", ResolveMountainRangeAnchor(planet, range));
            }

            foreach (var region in EnumerateNoiseRegionsOverlappingChunk(chunk, chunkAddressing, planet.RadiusMeters, noiseRegionGrid))
            {
                if (!processedNoiseRegions.Add((region.Face, region.RegionX, region.RegionZ)))
                    continue;

                if (!IsNoiseRegionInLoadedChunks(region, noiseRegionGrid, loadedChunkSet, chunkAddressing, planet.RadiusMeters))
                    continue;

                AddNoiseRegionLabel(planet, surfaceProvider, mountains, basins, labels, region, noiseRegionGrid, resolvedThresholds);
            }
        }

        return labels.Values.ToList();
    }

    private static void AddBasinLabel(
        PlanetDefinition planet,
        IPlanetSurfaceSampler surfaceProvider,
        Dictionary<(string KindLabel, long FeatureId), GeneratedSurfaceFeatureLabel> labels,
        BasinFeature basin)
    {
        var anchor = SurfaceFeatureLocalCoordinatesConverter.ToAddress(
            new SurfaceFeatureLocalCoordinates(basin.Face, basin.CenterLocalXMeters, basin.CenterLocalZMeters),
            planet.RadiusMeters);
        var sample = surfaceProvider.Sample(new SurfaceSampleRequest(planet.PlanetId, anchor));
        if (sample.WaterBodyKind == SurfaceWaterBodyKind.Ocean && sample.WaterDepthMeters > DeepWaterDepthMeters)
            return;

        var kindLabel = ResolveBasinKindLabel(basin.Kind, sample.WaterBodyKind);
        AddLabel(labels, basin.FeatureId, kindLabel, anchor);
    }

    private static void AddNoiseRegionLabel(
        PlanetDefinition planet,
        IPlanetSurfaceSampler surfaceProvider,
        IMountainRangeFeatureProvider mountains,
        IBasinFeatureProvider basins,
        Dictionary<(string KindLabel, long FeatureId), GeneratedSurfaceFeatureLabel> labels,
        SurfaceFeatureRegionIndex region,
        SurfaceFeatureRegionGrid noiseRegionGrid,
        SurfaceBiomeCalibratedThresholds biomeThresholds)
    {
        var centerLocal = GetNoiseRegionCenterLocal(region, noiseRegionGrid, planet.RadiusMeters);
        var anchor = SurfaceFeatureLocalCoordinatesConverter.ToAddress(centerLocal, planet.RadiusMeters);
        var request = new SurfaceSampleRequest(planet.PlanetId, anchor);

        if (ContainsDiscreteFeatureAt(mountains, basins, request, centerLocal))
            return;

        var sample = surfaceProvider.Sample(request);
        var featureId = ComputeNoiseRegionFeatureId(planet, region);

        if (sample.WaterBodyKind == SurfaceWaterBodyKind.Ocean && sample.WaterDepthMeters > DeepWaterDepthMeters)
        {
            AddLabel(labels, featureId, "Ocean", anchor);
            return;
        }

        if (sample.WaterBodyKind == SurfaceWaterBodyKind.Lake && sample.WaterDepthMeters > DeepWaterDepthMeters)
        {
            AddLabel(labels, featureId, "Lake", anchor);
            return;
        }

        if (sample.WaterBodyKind == SurfaceWaterBodyKind.FrozenBasin && sample.WaterDepthMeters > DeepWaterDepthMeters)
        {
            AddLabel(labels, featureId, "Frozen Basin", anchor);
            return;
        }

        var unitDirection = CubeSphereProjection.ToUnitSphere(anchor);
        var evaluation = TerrainHeightEvaluation.EvaluateNoiseLayers(planet, unitDirection);
        if (evaluation.BasinMask >= ContinentalBasinMaskThreshold)
        {
            AddLabel(labels, featureId, "Continental Basin", anchor);
            return;
        }

        var mountainScore = SurfaceLandformClassifier.ComputeMountainScore(
            planet.Terrain.Profile,
            evaluation,
            sample.NormalizedElevation,
            featureMountainUpliftMask: 0d);
        if (mountainScore >= biomeThresholds.MountainScoreThreshold)
        {
            AddLabel(labels, featureId, "Mountain Zone", anchor);
            return;
        }

        var hillScore = SurfaceLandformClassifier.ComputeHillScore(sample.NormalizedElevation, evaluation, featureMountainUpliftMask: 0d);
        if (hillScore >= biomeThresholds.HillsScoreThreshold)
        {
            AddLabel(labels, featureId, "Hill Zone", anchor);
        }
    }

    private static bool ContainsDiscreteFeatureAt(
        IMountainRangeFeatureProvider mountains,
        IBasinFeatureProvider basins,
        SurfaceSampleRequest request,
        SurfaceFeatureLocalCoordinates centerLocal)
    {
        foreach (var basin in basins.GetNearbyBasins(request))
        {
            if (basin.Face != centerLocal.Face)
                continue;

            var evaluation = BasinFeatureEvaluator.Evaluate(
                basin,
                centerLocal.LocalXMeters,
                centerLocal.LocalZMeters);
            if (evaluation.Strength > 0.2d)
                return true;
        }

        foreach (var range in mountains.GetNearbyMountainRanges(request))
        {
            if (range.Face != centerLocal.Face)
                continue;

            if (IsWithinMountainInfluence(centerLocal.LocalXMeters, centerLocal.LocalZMeters, range))
                return true;
        }

        return false;
    }

    private static bool ChunkIntersectsMountainRange(
        CubeSphereChunkCoordinate chunk,
        CubeSphereChunkAddressing chunkAddressing,
        double planetRadiusMeters,
        MountainRangeFeature range)
    {
        var bounds = chunkAddressing.GetChunkUvBounds(chunk);
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters);
        var minX = bounds.MinU * halfEdge;
        var maxX = bounds.MaxU * halfEdge;
        var minZ = bounds.MinV * halfEdge;
        var maxZ = bounds.MaxV * halfEdge;
        var centerX = (minX + maxX) * 0.5d;
        var centerZ = (minZ + maxZ) * 0.5d;

        return IsWithinMountainInfluence(centerX, centerZ, range)
            || IsWithinMountainInfluence(minX, minZ, range)
            || IsWithinMountainInfluence(maxX, minZ, range)
            || IsWithinMountainInfluence(minX, maxZ, range)
            || IsWithinMountainInfluence(maxX, maxZ, range);
    }

    private static bool IsWithinMountainInfluence(double localXMeters, double localZMeters, MountainRangeFeature range)
    {
        var influenceMeters = range.FoothillWidthMeters * 1.08d;
        var distance = TerrainShapeMath.DistanceToPolylineMeters(
            localXMeters,
            localZMeters,
            range.SpinePoints).DistanceMeters;
        if (distance <= influenceMeters)
            return true;

        foreach (var spur in range.Spurs)
        {
            var spurDistance = TerrainShapeMath.DistanceToPolylineMeters(
                localXMeters,
                localZMeters,
                spur.Points).DistanceMeters;
            if (spurDistance <= influenceMeters * spur.WidthScale)
                return true;
        }

        return false;
    }

    private static string ResolveBasinKindLabel(BasinFeatureKind basinKind, SurfaceWaterBodyKind waterBodyKind) =>
        waterBodyKind switch
        {
            SurfaceWaterBodyKind.Lake => "Lake",
            SurfaceWaterBodyKind.FrozenBasin => "Frozen Basin",
            SurfaceWaterBodyKind.DryBasin when basinKind == BasinFeatureKind.Volcanic => "Volcanic Basin",
            SurfaceWaterBodyKind.DryBasin when basinKind == BasinFeatureKind.Cryogenic => "Cryogenic Basin",
            _ => basinKind switch
            {
                BasinFeatureKind.Cryogenic => "Cryogenic Basin",
                BasinFeatureKind.Volcanic => "Volcanic Basin",
                _ => "Lowland Basin",
            },
        };

    private static long ComputeNoiseRegionFeatureId(PlanetDefinition planet, SurfaceFeatureRegionIndex region)
    {
        unchecked
        {
            var seed = SurfaceFeatureRegionGrid.ComputeRegionSeed(
                planet.Terrain.Seed,
                planet.Terrain.GeneratorVersion,
                region);
            return ((long)seed << 16) | (NoiseRegionLabelKindSalt & 0xFFFF);
        }
    }

    private static SurfaceFeatureLocalCoordinates GetNoiseRegionCenterLocal(
        SurfaceFeatureRegionIndex region,
        SurfaceFeatureRegionGrid grid,
        double planetRadiusMeters)
    {
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters);
        var centerX = ((region.RegionX + 0.5d) * grid.RegionSizeMeters) - halfEdge;
        var centerZ = ((region.RegionZ + 0.5d) * grid.RegionSizeMeters) - halfEdge;
        return new SurfaceFeatureLocalCoordinates(region.Face, centerX, centerZ);
    }

    private static IEnumerable<SurfaceFeatureRegionIndex> EnumerateNoiseRegionsOverlappingChunk(
        CubeSphereChunkCoordinate chunk,
        CubeSphereChunkAddressing chunkAddressing,
        double planetRadiusMeters,
        SurfaceFeatureRegionGrid noiseRegionGrid)
    {
        var bounds = chunkAddressing.GetChunkUvBounds(chunk);
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters);
        var minX = bounds.MinU * halfEdge;
        var maxX = bounds.MaxU * halfEdge;
        var minZ = bounds.MinV * halfEdge;
        var maxZ = bounds.MaxV * halfEdge;

        var minRegionX = (int)Math.Floor((minX + halfEdge) / noiseRegionGrid.RegionSizeMeters);
        var maxRegionX = (int)Math.Floor((maxX + halfEdge) / noiseRegionGrid.RegionSizeMeters);
        var minRegionZ = (int)Math.Floor((minZ + halfEdge) / noiseRegionGrid.RegionSizeMeters);
        var maxRegionZ = (int)Math.Floor((maxZ + halfEdge) / noiseRegionGrid.RegionSizeMeters);

        for (var regionZ = minRegionZ; regionZ <= maxRegionZ; regionZ++)
        {
            for (var regionX = minRegionX; regionX <= maxRegionX; regionX++)
                yield return new SurfaceFeatureRegionIndex(chunk.FaceId, regionX, regionZ);
        }
    }

    private static bool IsFeatureInLoadedChunks(
        CubeSphereFaceId face,
        double localXMeters,
        double localZMeters,
        ISet<CubeSphereChunkCoordinate> loadedChunks,
        CubeSphereChunkAddressing chunkAddressing,
        double planetRadiusMeters)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(
            new SurfaceFeatureLocalCoordinates(face, localXMeters, localZMeters),
            planetRadiusMeters);
        var chunk = chunkAddressing.ToChunkCoordinate(address);
        return loadedChunks.Contains(chunk);
    }

    private static bool IsNoiseRegionInLoadedChunks(
        SurfaceFeatureRegionIndex region,
        SurfaceFeatureRegionGrid noiseRegionGrid,
        ISet<CubeSphereChunkCoordinate> loadedChunks,
        CubeSphereChunkAddressing chunkAddressing,
        double planetRadiusMeters)
    {
        var centerLocal = GetNoiseRegionCenterLocal(region, noiseRegionGrid, planetRadiusMeters);
        return IsFeatureInLoadedChunks(
            centerLocal.Face,
            centerLocal.LocalXMeters,
            centerLocal.LocalZMeters,
            loadedChunks,
            chunkAddressing,
            planetRadiusMeters);
    }

    private static void AddLabel(
        Dictionary<(string KindLabel, long FeatureId), GeneratedSurfaceFeatureLabel> labels,
        long featureId,
        string kindLabel,
        CubeSphereSurfaceAddress anchor)
    {
        labels[(kindLabel, featureId)] = new GeneratedSurfaceFeatureLabel(featureId, kindLabel, anchor);
    }

    private static CubeSphereSurfaceAddress ResolveMountainRangeAnchor(
        PlanetDefinition planet,
        MountainRangeFeature range)
    {
        if (range.SpineUnitDirections.Count >= 2)
        {
            var direction = range.SpineUnitDirections[range.SpineUnitDirections.Count / 2].Normalize();
            return CubeSphereProjection.FromUnitSphere(direction, planet.RadiusMeters);
        }

        var midpoint = MountainRangeFeature.GetSpineMidpoint(range);
        return SurfaceFeatureLocalCoordinatesConverter.ToAddress(
            new SurfaceFeatureLocalCoordinates(range.Face, midpoint.XMeters, midpoint.ZMeters),
            planet.RadiusMeters);
    }

    private static CubeSphereSurfaceAddress ResolveRiftValleyAnchor(
        PlanetDefinition planet,
        RiftValleyFeature rift)
    {
        var direction = rift.SpineUnitDirections[rift.SpineUnitDirections.Count / 2].Normalize();
        return CubeSphereProjection.FromUnitSphere(direction, planet.RadiusMeters);
    }
}
