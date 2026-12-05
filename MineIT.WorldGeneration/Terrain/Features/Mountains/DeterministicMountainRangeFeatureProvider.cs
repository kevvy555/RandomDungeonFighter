using System.Collections.Concurrent;

namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public sealed class DeterministicMountainRangeFeatureProvider : IMountainRangeFeatureProvider
{
    private static readonly IReadOnlyList<MountainRangeFeature> EmptyMountainRanges = Array.Empty<MountainRangeFeature>();

    private readonly PlanetDefinition _planet;
    private readonly SurfaceFeatureRegionGrid _regionGrid;
    private readonly TerrainFeaturePlacementField? _placementField;
    private readonly ConcurrentDictionary<SurfaceFeatureRegionIndex, Lazy<IReadOnlyList<MountainRangeFeature>>> _regionCache = new();
    private readonly ConcurrentDictionary<SurfaceFeatureRegionIndex, IReadOnlyList<MountainRangeFeature>> _nearbyCache = new();
    private readonly Lazy<IReadOnlyList<MountainRangeFeature>> _allFeatures;

    public DeterministicMountainRangeFeatureProvider(PlanetDefinition planet)
        : this(planet, placementField: null)
    {
    }

    public DeterministicMountainRangeFeatureProvider(
        PlanetDefinition planet,
        TerrainFeaturePlacementField? placementField)
    {
        _planet = planet;
        var profile = planet.Terrain.Profile;
        _regionGrid = new SurfaceFeatureRegionGrid(profile.MountainFeatureRegionSizeMeters, planet.RadiusMeters);
        _placementField = placementField;
        _allFeatures = new Lazy<IReadOnlyList<MountainRangeFeature>>(
            BuildAllMountainRanges,
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public IReadOnlyList<MountainRangeFeature> GetAllMountainRanges() => _allFeatures.Value;

    public IReadOnlyList<MountainRangeFeature> GetNearbyMountainRanges(SurfaceSampleRequest request)
    {
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(request.Address, _planet.RadiusMeters);
        var centerRegion = _regionGrid.GetRegionIndex(local);

        return _nearbyCache.GetOrAdd(centerRegion, _ => BuildNearbyMountainRanges(centerRegion, local.Face));
    }

    private IReadOnlyList<MountainRangeFeature> BuildNearbyMountainRanges(
        SurfaceFeatureRegionIndex centerRegion,
        CubeSphereFaceId face)
    {
        var features = new List<MountainRangeFeature>();
        foreach (var region in _regionGrid.EnumerateNeighboringRegions(centerRegion))
        {
            if (region.Face != face)
                continue;

            features.AddRange(GetOrBuildRegion(region));
        }

        return features;
    }

    private IReadOnlyList<MountainRangeFeature> GetOrBuildRegion(SurfaceFeatureRegionIndex region) =>
        _regionCache.GetOrAdd(
            region,
            r => new Lazy<IReadOnlyList<MountainRangeFeature>>(
                () => BuildRegionMountainRangesCore(r),
                LazyThreadSafetyMode.ExecutionAndPublication)).Value;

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

    private IReadOnlyList<MountainRangeFeature> BuildRegionMountainRangesCore(SurfaceFeatureRegionIndex region)
    {
        var profile = _planet.Terrain.Profile;
        var parameters = MountainRangeArchetypeParameters.Get(_planet);
        var regionSeed = SurfaceFeatureRegionGrid.ComputeRegionSeed(
            _planet.Terrain.Seed,
            _planet.Terrain.GeneratorVersion,
            region);
        var rng = regionSeed;
        var candidateCount = (int)Math.Floor(
            SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)
            * profile.MountainRangeFrequency
            * parameters.CandidateMultiplier
            * 2.5d);
        candidateCount = Math.Max(candidateCount, parameters.MinCandidatesPerRegion);

        var dryLandCells = _placementField?.GetDryLandPlacementCells(region, _regionGrid);
        if (_placementField?.RequiresDryLandFeatures == true && dryLandCells is { Count: 0 })
            return EmptyMountainRanges;

        var features = new List<MountainRangeFeature>(candidateCount);
        var acceptedProvider = new AcceptedMountainRangeProvider(features);
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(_planet.RadiusMeters);
        var regionOriginX = (region.RegionX * _regionGrid.RegionSizeMeters) - halfEdge;
        var regionOriginZ = (region.RegionZ * _regionGrid.RegionSizeMeters) - halfEdge;

        for (var i = 0; i < candidateCount; i++)
        {
            MountainRangeFeature? accepted = null;
            for (var attempt = 0; attempt < parameters.MaxPlacementAttemptsPerCandidate; attempt++)
            {
                var (startX, startZ) = PickStartPoint(
                    region,
                    regionOriginX,
                    regionOriginZ,
                    dryLandCells,
                    ref rng);
                var heading = SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * Math.PI * 2d;
                var tier = MountainRangeFeatureFactory.RollTier(ref rng, parameters);
                var geometry = MountainRangeFeatureFactory.ResolveTierGeometry(
                    tier,
                    _planet.RadiusMeters,
                    profile.MountainAmplitudeMeters,
                    ref rng);
                var heightJitter = MountainRangeFeatureFactory.Lerp(0.72d, 1.38d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
                var maxHeightMeters = geometry.MaxHeightMeters * heightJitter;

                var spine = MountainRangeFeatureFactory.BuildSpine(
                    startX,
                    startZ,
                    heading,
                    geometry.SegmentCount,
                    geometry.StepMeters,
                    parameters,
                    ref rng);
                if (spine.Count < 2)
                    continue;

                var centerLocal = new SurfaceFeatureLocalCoordinates(region.Face, spine[0].XMeters, spine[0].ZMeters);
                var featureId = ((long)regionSeed << 16) | ((long)((i * 10) + attempt + 100) & 0xFFFF);
                if (!MountainPlacementSuitability.IsSuitableMountainSite(_planet, acceptedProvider, centerLocal, featureId))
                    continue;

                var featureSeed = unchecked((int)(regionSeed + (i * 2_003) + (attempt * 97) + 31));
                var falloffPower = MountainRangeFeatureFactory.Lerp(parameters.FalloffPowerMin, parameters.FalloffPowerMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
                var ridgeSharpness = MountainRangeFeatureFactory.Lerp(parameters.RidgeSharpnessMin, parameters.RidgeSharpnessMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
                var peakDensity = MountainRangeFeatureFactory.Lerp(parameters.PeakDensityMin, parameters.PeakDensityMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
                var foothillScale = MountainRangeFeatureFactory.Lerp(parameters.FoothillWidthScaleMin, parameters.FoothillWidthScaleMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
                var spurs = MountainRangeFeatureFactory.BuildSpurs(spine, geometry.SpurCount, geometry.CoreWidthMeters, ref rng);
                var passes = MountainRangeFeatureFactory.BuildPasses(geometry.PassCount, geometry.CoreWidthMeters, ref rng);

                accepted = new MountainRangeFeature(
                    FeatureId: featureId,
                    Face: region.Face,
                    SpinePoints: spine,
                    SpineUnitDirections: Array.Empty<Vector3D>(),
                    Spurs: spurs,
                    Passes: passes,
                    CoreWidthMeters: geometry.CoreWidthMeters,
                    FoothillWidthMeters: geometry.CoreWidthMeters * foothillScale,
                    MaxHeightMeters: maxHeightMeters,
                    Tier: tier,
                    FalloffPower: falloffPower,
                    RidgeSharpness: ridgeSharpness,
                    PeakDensity: peakDensity,
                    Seed: featureSeed);
                break;
            }

            if (accepted is not null)
                features.Add(accepted);
        }

        return features.Count == 0 ? EmptyMountainRanges : features;
    }

    private IReadOnlyList<MountainRangeFeature> BuildAllMountainRanges()
    {
        var features = new Dictionary<long, MountainRangeFeature>();
        foreach (var region in _regionGrid.EnumerateAllRegions())
        {
            foreach (var feature in GetOrBuildRegion(region))
                features.TryAdd(feature.FeatureId, feature);
        }

        return features.Count == 0
            ? EmptyMountainRanges
            : features.Values.ToList();
    }

    private (double X, double Z) PickStartPoint(
        SurfaceFeatureRegionIndex region,
        double regionOriginX,
        double regionOriginZ,
        IReadOnlyList<DryLandPlacementCell>? dryLandCells,
        ref int rng)
    {
        if (dryLandCells is { Count: > 0 })
        {
            var cell = dryLandCells[(int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * dryLandCells.Count)];
            return (cell.LocalXMeters, cell.LocalZMeters);
        }

        return (
            regionOriginX + (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * _regionGrid.RegionSizeMeters),
            regionOriginZ + (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * _regionGrid.RegionSizeMeters));
    }

    private sealed class AcceptedMountainRangeProvider : IMountainRangeFeatureProvider
    {
        private readonly IReadOnlyList<MountainRangeFeature> _accepted;

        public AcceptedMountainRangeProvider(IReadOnlyList<MountainRangeFeature> accepted) =>
            _accepted = accepted;

        public IReadOnlyList<MountainRangeFeature> GetNearbyMountainRanges(SurfaceSampleRequest request) =>
            _accepted;

        public IReadOnlyList<MountainRangeFeature> GetAllMountainRanges() => _accepted;
    }
}
