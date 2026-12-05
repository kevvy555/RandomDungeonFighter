using System.Collections.Concurrent;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Features.Basins;

public sealed class DeterministicBasinFeatureProvider : IBasinFeatureProvider
{
    private static readonly IReadOnlyList<BasinFeature> EmptyBasins = Array.Empty<BasinFeature>();

    private readonly PlanetDefinition _planet;
    private readonly SurfaceFeatureRegionGrid _regionGrid;
    private readonly TerrainFeaturePlacementField _placementField;
    private readonly ConcurrentDictionary<SurfaceFeatureRegionIndex, IReadOnlyList<BasinFeature>> _regionCache = new();
    private readonly ConcurrentDictionary<SurfaceFeatureRegionIndex, IReadOnlyList<BasinFeature>> _nearbyCache = new();

    public DeterministicBasinFeatureProvider(PlanetDefinition planet)
        : this(planet, new DeterministicMountainRangeFeatureProvider(planet))
    {
    }

    public DeterministicBasinFeatureProvider(PlanetDefinition planet, IMountainRangeFeatureProvider mountainRanges)
        : this(planet, mountainRanges, new TerrainFeaturePlacementField(planet, mountainRanges))
    {
    }

    public DeterministicBasinFeatureProvider(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        TerrainFeaturePlacementField placementField)
    {
        _planet = planet;
        var profile = planet.Terrain.Profile;
        _regionGrid = new SurfaceFeatureRegionGrid(profile.WaterbodyFeatureRegionSizeMeters, planet.RadiusMeters);
        _placementField = placementField;
    }

    public IReadOnlyList<BasinFeature> GetNearbyBasins(SurfaceSampleRequest request)
    {
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(request.Address, _planet.RadiusMeters);
        var centerRegion = _regionGrid.GetRegionIndex(local);

        return _nearbyCache.GetOrAdd(centerRegion, _ => BuildNearbyBasins(centerRegion, local.Face));
    }

    private IReadOnlyList<BasinFeature> BuildNearbyBasins(
        SurfaceFeatureRegionIndex centerRegion,
        CubeSphereFaceId face)
    {
        var features = new List<BasinFeature>();
        foreach (var region in _regionGrid.EnumerateNeighboringRegions(centerRegion))
        {
            if (region.Face != face)
                continue;

            features.AddRange(GetOrBuildRegion(region));
        }

        return features;
    }

    private IReadOnlyList<BasinFeature> GetOrBuildRegion(SurfaceFeatureRegionIndex region) =>
        _regionCache.GetOrAdd(region, BuildRegionBasins);

    internal void WarmRegionsForLocalBounds(
        CubeSphereFaceId face,
        double minLocalX,
        double maxLocalX,
        double minLocalZ,
        double maxLocalZ)
    {
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(_planet.RadiusMeters);
        var minRegionX = (int)Math.Floor((minLocalX + halfEdge) / _regionGrid.RegionSizeMeters);
        var maxRegionX = (int)Math.Floor((maxLocalX + halfEdge) / _regionGrid.RegionSizeMeters);
        var minRegionZ = (int)Math.Floor((minLocalZ + halfEdge) / _regionGrid.RegionSizeMeters);
        var maxRegionZ = (int)Math.Floor((maxLocalZ + halfEdge) / _regionGrid.RegionSizeMeters);

        for (var regionZ = minRegionZ; regionZ <= maxRegionZ; regionZ++)
        {
            for (var regionX = minRegionX; regionX <= maxRegionX; regionX++)
                GetOrBuildRegion(new SurfaceFeatureRegionIndex(face, regionX, regionZ));
        }
    }

    private IReadOnlyList<BasinFeature> BuildRegionBasins(SurfaceFeatureRegionIndex region)
    {
        var dryLandCells = _placementField.GetDryLandPlacementCells(region, _regionGrid);
        if (_placementField.RequiresDryLandFeatures && dryLandCells.Count == 0)
            return EmptyBasins;

        var accepted = new List<BasinFeature>();
        var profile = _planet.Terrain.Profile;
        var regionSeed = SurfaceFeatureRegionGrid.ComputeRegionSeed(
            _planet.Terrain.Seed,
            _planet.Terrain.GeneratorVersion,
            region);
        var rng = regionSeed;
        var candidateMultiplier = ResolveCandidateMultiplier(_planet);
        var candidateCount = (int)Math.Floor(
            SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * profile.WaterbodyPlacementFrequency * candidateMultiplier);
        var radiusKm = _planet.RadiusMeters / 1_000d;
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(_planet.RadiusMeters);
        var regionOriginX = (region.RegionX * _regionGrid.RegionSizeMeters) - halfEdge;
        var regionOriginZ = (region.RegionZ * _regionGrid.RegionSizeMeters) - halfEdge;

        for (var i = 0; i < candidateCount; i++)
        {
            if (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) > profile.WaterbodyPlacementFrequency)
                continue;

            double centerX;
            double centerZ;
            if (_placementField.RequiresDryLandFeatures)
            {
                var cell = dryLandCells[(int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * dryLandCells.Count)];
                centerX = cell.LocalXMeters;
                centerZ = cell.LocalZMeters;
                var centerLocal = new SurfaceFeatureLocalCoordinates(region.Face, centerX, centerZ);
                if (!_placementField.IsDryLandFeatureAllowedAt(centerLocal))
                    continue;
            }
            else
            {
                centerX = regionOriginX + (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * _regionGrid.RegionSizeMeters);
                centerZ = regionOriginZ + (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * _regionGrid.RegionSizeMeters);
            }

            var parameters = ResolveBasinParameters(_planet, profile, ref rng);
            if (_planet.ResolvedFeatureFlags.EnableInlandHydrologyLakes
                && parameters.Kind == BasinFeatureKind.Lowland)
            {
                continue;
            }

            var isPond = parameters.Kind == BasinFeatureKind.Lowland
                && SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < profile.SmallWaterbodyFraction;

            var majorRadiusMin = isPond
                ? profile.PondMaxMajorRadiusMeters * 0.35d
                : profile.LakeMinMajorRadiusMeters;
            var majorRadiusMax = isPond
                ? profile.PondMaxMajorRadiusMeters
                : profile.LakeMajorRadiusMaxMeters;

            var rolledMajorRadius = Lerp(majorRadiusMin, majorRadiusMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var majorRadius = WaterbodySizeScaling.ApplySoftBounds(
                rolledMajorRadius,
                majorRadiusMin,
                _planet.RadiusMeters,
                radiusKm);

            var minorRatio = Lerp(parameters.MinorRatioMin, parameters.MinorRatioMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var minorRadius = majorRadius * minorRatio;
            var rotation = SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * Math.PI * 2d;
            var depthScale = isPond
                ? Lerp(0.25d, 0.45d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng))
                : Lerp(parameters.DepthScaleMin, parameters.DepthScaleMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var depth = profile.BasinDepthMeters * depthScale;
            var rim = Lerp(parameters.RimMin, parameters.RimMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var shelfWidth = Lerp(parameters.ShelfWidthMin, parameters.ShelfWidthMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var floorFlatness = Lerp(parameters.FloorFlatnessMin, parameters.FloorFlatnessMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var irregularity = Lerp(parameters.IrregularityMin, parameters.IrregularityMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var irregularityWavelength = Lerp(parameters.IrregularityWavelengthMin, parameters.IrregularityWavelengthMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var featureSeed = unchecked((int)(regionSeed + (i * 1_009) + 17));

            accepted.Add(new BasinFeature(
                FeatureId: ((long)regionSeed << 16) | ((long)i & 0xFFFF),
                Kind: parameters.Kind,
                Face: region.Face,
                CenterLocalXMeters: centerX,
                CenterLocalZMeters: centerZ,
                MajorRadiusMeters: majorRadius,
                MinorRadiusMeters: minorRadius,
                RotationRadians: rotation,
                MaxDepthMeters: depth,
                RimHeightMeters: rim,
                ShelfWidthFraction: shelfWidth,
                FloorFlatness: floorFlatness,
                IrregularityStrength: irregularity,
                IrregularityWavelengthMeters: irregularityWavelength,
                Seed: featureSeed));
        }

        return accepted;
    }

    internal static double ResolveCandidateMultiplier(PlanetDefinition planet)
    {
        var elevation = planet.GenerationProfile.Elevation;
        var moisture = planet.GenerationProfile.Moisture;
        return 3d
            + (moisture.WaterPresence * 5d)
            + (elevation.BasinStrength * 2d);
    }

    internal static ArchetypeBasinParameters ResolveBasinParameters(
        PlanetDefinition planet,
        PlanetTerrainProfile profile,
        ref int rng)
    {
        var geology = planet.GenerationProfile.Geology;
        var moisture = planet.GenerationProfile.Moisture;
        var temperature = planet.GenerationProfile.Temperature;

        if (geology.Volcanism >= 0.55f
            && SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < Math.Clamp(geology.Volcanism, 0f, 1f))
        {
            return VolcanicBasinParameters;
        }

        if ((moisture.IcePotential >= 0.85f && moisture.LiquidStability < 0.45f)
            || temperature.BaseTemperatureC <= -20f)
        {
            return CryogenicBasinParameters;
        }

        return CreateLowlandBasinParameters(profile, moisture);
    }

    private static ArchetypeBasinParameters CreateLowlandBasinParameters(
        PlanetTerrainProfile profile,
        MoistureGenerationProfile moisture)
    {
        var moistureLevel = Math.Clamp(moisture.MoistureLevel, 0f, 1f);
        var minorRatioMax = Lerp(0.55d, 0.88d, moistureLevel);
        return new ArchetypeBasinParameters(
            BasinFeatureKind.Lowland,
            MajorRadiusMin: profile.LakeMinMajorRadiusMeters,
            MajorRadiusMax: profile.LakeMajorRadiusMaxMeters,
            MinorRatioMin: 0.55d,
            MinorRatioMax: minorRatioMax,
            DepthScaleMin: 0.60d,
            DepthScaleMax: 1.05d,
            RimMin: 3d,
            RimMax: 10d,
            IrregularityMin: 0.08d,
            IrregularityMax: 0.18d,
            IrregularityWavelengthMin: 800d,
            IrregularityWavelengthMax: 1_600d,
            ShelfWidthMin: 0.14d,
            ShelfWidthMax: 0.22d,
            FloorFlatnessMin: 0.55d,
            FloorFlatnessMax: 0.85d);
    }

    private static readonly ArchetypeBasinParameters CryogenicBasinParameters = new(
        BasinFeatureKind.Cryogenic,
        MajorRadiusMin: 800d,
        MajorRadiusMax: 2_400d,
        MinorRatioMin: 0.75d,
        MinorRatioMax: 0.95d,
        DepthScaleMin: 0.35d,
        DepthScaleMax: 0.65d,
        RimMin: 2d,
        RimMax: 8d,
        IrregularityMin: 0.02d,
        IrregularityMax: 0.06d,
        IrregularityWavelengthMin: 1_200d,
        IrregularityWavelengthMax: 2_000d,
        ShelfWidthMin: 0.12d,
        ShelfWidthMax: 0.20d,
        FloorFlatnessMin: 0.7d,
        FloorFlatnessMax: 0.9d);

    private static readonly ArchetypeBasinParameters VolcanicBasinParameters = new(
        BasinFeatureKind.Volcanic,
        MajorRadiusMin: 300d,
        MajorRadiusMax: 900d,
        MinorRatioMin: 0.50d,
        MinorRatioMax: 0.75d,
        DepthScaleMin: 0.85d,
        DepthScaleMax: 1.4d,
        RimMin: 15d,
        RimMax: 40d,
        IrregularityMin: 0.12d,
        IrregularityMax: 0.25d,
        IrregularityWavelengthMin: 600d,
        IrregularityWavelengthMax: 1_400d,
        ShelfWidthMin: 0.08d,
        ShelfWidthMax: 0.14d,
        FloorFlatnessMin: 0.3d,
        FloorFlatnessMax: 0.5d);

    private static double Lerp(double min, double max, double t) => min + ((max - min) * t);

    internal readonly record struct ArchetypeBasinParameters(
        BasinFeatureKind Kind,
        double MajorRadiusMin,
        double MajorRadiusMax,
        double MinorRatioMin,
        double MinorRatioMax,
        double DepthScaleMin,
        double DepthScaleMax,
        double RimMin,
        double RimMax,
        double IrregularityMin,
        double IrregularityMax,
        double IrregularityWavelengthMin,
        double IrregularityWavelengthMax,
        double ShelfWidthMin,
        double ShelfWidthMax,
        double FloorFlatnessMin,
        double FloorFlatnessMax);
}
