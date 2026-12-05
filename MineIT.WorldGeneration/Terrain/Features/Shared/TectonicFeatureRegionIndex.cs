using System.Collections.Concurrent;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Features.Shared;

internal static class TectonicFeatureRegionIndex
{
    internal static Dictionary<SurfaceFeatureRegionIndex, MountainRangeFeature[]> BuildMountainIndex(
        PlanetDefinition planet,
        SurfaceFeatureRegionGrid regionGrid,
        IReadOnlyList<MountainRangeFeature> features)
    {
        var mutable = new Dictionary<SurfaceFeatureRegionIndex, HashSet<MountainRangeFeature>>();
        foreach (var feature in features)
        {
            var reachRegions = SurfaceFeatureRegionGrid.ComputeRegionReach(
                feature.FoothillWidthMeters,
                regionGrid.RegionSizeMeters);
            foreach (var spineRegion in EnumerateSpineRegions(planet, regionGrid, feature))
                TagRegions(mutable, spineRegion, reachRegions, feature);
        }

        return Freeze(mutable);
    }

    internal static Dictionary<SurfaceFeatureRegionIndex, RiftValleyFeature[]> BuildRiftIndex(
        PlanetDefinition planet,
        SurfaceFeatureRegionGrid regionGrid,
        IReadOnlyList<RiftValleyFeature> features)
    {
        var mutable = new Dictionary<SurfaceFeatureRegionIndex, HashSet<RiftValleyFeature>>();
        foreach (var feature in features)
        {
            var reachRegions = SurfaceFeatureRegionGrid.ComputeRegionReach(
                feature.TroughWidthMeters,
                regionGrid.RegionSizeMeters);
            foreach (var spineRegion in EnumerateSpineRegions(planet, regionGrid, feature.SpineUnitDirections))
                TagRegions(mutable, spineRegion, reachRegions, feature);
        }

        return Freeze(mutable);
    }

    internal static bool IsNearCubeFaceEdge(
        SurfaceFeatureLocalCoordinates local,
        double planetRadiusMeters,
        double marginMeters)
    {
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters);
        var min = (-halfEdge) + marginMeters;
        var max = halfEdge - marginMeters;
        return local.LocalXMeters < min
            || local.LocalXMeters > max
            || local.LocalZMeters < min
            || local.LocalZMeters > max;
    }

    private static IEnumerable<SurfaceFeatureRegionIndex> EnumerateSpineRegions(
        PlanetDefinition planet,
        SurfaceFeatureRegionGrid regionGrid,
        MountainRangeFeature feature)
    {
        if (feature.SpineUnitDirections.Count >= 2)
        {
            foreach (var direction in feature.SpineUnitDirections)
            {
                var address = CubeSphereProjection.FromUnitSphere(direction, planet.RadiusMeters);
                var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);
                yield return regionGrid.GetRegionIndex(local);
            }

            yield break;
        }

        foreach (var point in feature.SpinePoints)
        {
            yield return regionGrid.GetRegionIndex(new SurfaceFeatureLocalCoordinates(
                feature.Face,
                point.XMeters,
                point.ZMeters));
        }
    }

    private static IEnumerable<SurfaceFeatureRegionIndex> EnumerateSpineRegions(
        PlanetDefinition planet,
        SurfaceFeatureRegionGrid regionGrid,
        IReadOnlyList<Vector3D> spineUnitDirections)
    {
        foreach (var direction in spineUnitDirections)
        {
            var address = CubeSphereProjection.FromUnitSphere(direction, planet.RadiusMeters);
            var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);
            yield return regionGrid.GetRegionIndex(local);
        }
    }

    private static void TagRegions<TFeature>(
        Dictionary<SurfaceFeatureRegionIndex, HashSet<TFeature>> mutable,
        SurfaceFeatureRegionIndex spineRegion,
        int reachRegions,
        TFeature feature)
    {
        for (var dz = -reachRegions; dz <= reachRegions; dz++)
        {
            for (var dx = -reachRegions; dx <= reachRegions; dx++)
            {
                var region = new SurfaceFeatureRegionIndex(
                    spineRegion.Face,
                    spineRegion.RegionX + dx,
                    spineRegion.RegionZ + dz);
                if (!mutable.TryGetValue(region, out var set))
                {
                    set = [];
                    mutable[region] = set;
                }

                set.Add(feature);
            }
        }
    }

    private static Dictionary<SurfaceFeatureRegionIndex, TFeature[]> Freeze<TFeature>(
        Dictionary<SurfaceFeatureRegionIndex, HashSet<TFeature>> mutable)
    {
        var frozen = new Dictionary<SurfaceFeatureRegionIndex, TFeature[]>(mutable.Count);
        foreach (var (region, features) in mutable)
            frozen[region] = features.ToArray();

        return frozen;
    }
}

internal sealed class TectonicMountainRegionLookup
{
    private static readonly IReadOnlyList<MountainRangeFeature> EmptyMountainRanges = Array.Empty<MountainRangeFeature>();

    private readonly PlanetDefinition _planet;
    private readonly MountainRangeFeature[] _allFeatures;
    private readonly Dictionary<SurfaceFeatureRegionIndex, MountainRangeFeature[]> _index;
    private readonly SurfaceFeatureRegionGrid _regionGrid;
    private readonly double _faceEdgeMarginMeters;
    private readonly ConcurrentDictionary<SurfaceFeatureRegionIndex, IReadOnlyList<MountainRangeFeature>> _nearbyCache = new();

    public TectonicMountainRegionLookup(
        PlanetDefinition planet,
        SurfaceFeatureRegionGrid regionGrid,
        IReadOnlyList<MountainRangeFeature> features)
    {
        _planet = planet;
        _regionGrid = regionGrid;
        _allFeatures = features is MountainRangeFeature[] array ? array : features.ToArray();
        _index = TectonicFeatureRegionIndex.BuildMountainIndex(planet, regionGrid, _allFeatures);
        _faceEdgeMarginMeters = _allFeatures.Length == 0
            ? 0d
            : _allFeatures.Max(feature => feature.FoothillWidthMeters) * SurfaceFeatureRegionGrid.FeatureInfluenceMargin;
    }

    public IReadOnlyList<MountainRangeFeature> GetAllMountainRanges() => _allFeatures;

    public IReadOnlyList<MountainRangeFeature> GetNearbyMountainRanges(SurfaceSampleRequest request)
    {
        if (_allFeatures.Length == 0)
            return EmptyMountainRanges;

        var unitDirection = CubeSphereProjection.ToUnitSphere(request.Address);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(request.Address, _planet.RadiusMeters);
        var centerRegion = _regionGrid.GetRegionIndex(local);
        return _nearbyCache.GetOrAdd(centerRegion, _ => BuildNearby(unitDirection, local, centerRegion));
    }

    private IReadOnlyList<MountainRangeFeature> BuildNearby(
        Vector3D unitDirection,
        SurfaceFeatureLocalCoordinates local,
        SurfaceFeatureRegionIndex centerRegion)
    {
        var candidates = ResolveCandidates(local, centerRegion);
        if (candidates.Length == 0)
            return EmptyMountainRanges;

        MountainRangeFeature[]? nearby = null;
        var count = 0;
        foreach (var feature in candidates)
        {
            if (!TectonicFeatureSpatialQuery.IsMountainWithinInfluence(_planet, unitDirection, local, feature))
                continue;

            nearby ??= new MountainRangeFeature[candidates.Length];
            nearby[count++] = feature;
        }

        if (count == 0)
            return EmptyMountainRanges;

        if (count == nearby!.Length)
            return nearby;

        var trimmed = new MountainRangeFeature[count];
        Array.Copy(nearby, trimmed, count);
        return trimmed;
    }

    private ReadOnlySpan<MountainRangeFeature> ResolveCandidates(
        SurfaceFeatureLocalCoordinates local,
        SurfaceFeatureRegionIndex centerRegion)
    {
        if (TectonicFeatureRegionIndex.IsNearCubeFaceEdge(local, _planet.RadiusMeters, _faceEdgeMarginMeters))
            return _allFeatures;

        return _index.TryGetValue(centerRegion, out var candidates)
            ? candidates
            : ReadOnlySpan<MountainRangeFeature>.Empty;
    }
}

internal sealed class TectonicRiftRegionLookup
{
    private static readonly IReadOnlyList<RiftValleyFeature> EmptyRiftValleys = Array.Empty<RiftValleyFeature>();

    private readonly PlanetDefinition _planet;
    private readonly RiftValleyFeature[] _allFeatures;
    private readonly Dictionary<SurfaceFeatureRegionIndex, RiftValleyFeature[]> _index;
    private readonly SurfaceFeatureRegionGrid _regionGrid;
    private readonly double _faceEdgeMarginMeters;
    private readonly ConcurrentDictionary<SurfaceFeatureRegionIndex, IReadOnlyList<RiftValleyFeature>> _nearbyCache = new();

    public TectonicRiftRegionLookup(
        PlanetDefinition planet,
        SurfaceFeatureRegionGrid regionGrid,
        IReadOnlyList<RiftValleyFeature> features)
    {
        _planet = planet;
        _regionGrid = regionGrid;
        _allFeatures = features is RiftValleyFeature[] array ? array : features.ToArray();
        _index = TectonicFeatureRegionIndex.BuildRiftIndex(planet, regionGrid, _allFeatures);
        _faceEdgeMarginMeters = _allFeatures.Length == 0
            ? 0d
            : _allFeatures.Max(feature => feature.TroughWidthMeters) * SurfaceFeatureRegionGrid.FeatureInfluenceMargin;
    }

    public IReadOnlyList<RiftValleyFeature> GetAllRiftValleys() => _allFeatures;

    public IReadOnlyList<RiftValleyFeature> GetNearbyRiftValleys(SurfaceSampleRequest request)
    {
        if (_allFeatures.Length == 0)
            return EmptyRiftValleys;

        var unitDirection = CubeSphereProjection.ToUnitSphere(request.Address);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(request.Address, _planet.RadiusMeters);
        var centerRegion = _regionGrid.GetRegionIndex(local);
        return _nearbyCache.GetOrAdd(centerRegion, _ => BuildNearby(unitDirection, local, centerRegion));
    }

    private IReadOnlyList<RiftValleyFeature> BuildNearby(
        Vector3D unitDirection,
        SurfaceFeatureLocalCoordinates local,
        SurfaceFeatureRegionIndex centerRegion)
    {
        var candidates = ResolveCandidates(local, centerRegion);
        if (candidates.Length == 0)
            return EmptyRiftValleys;

        RiftValleyFeature[]? nearby = null;
        var count = 0;
        foreach (var feature in candidates)
        {
            if (!TectonicFeatureSpatialQuery.IsRiftWithinInfluence(_planet, unitDirection, feature))
                continue;

            nearby ??= new RiftValleyFeature[candidates.Length];
            nearby[count++] = feature;
        }

        if (count == 0)
            return EmptyRiftValleys;

        if (count == nearby!.Length)
            return nearby;

        var trimmed = new RiftValleyFeature[count];
        Array.Copy(nearby, trimmed, count);
        return trimmed;
    }

    private ReadOnlySpan<RiftValleyFeature> ResolveCandidates(
        SurfaceFeatureLocalCoordinates local,
        SurfaceFeatureRegionIndex centerRegion)
    {
        if (TectonicFeatureRegionIndex.IsNearCubeFaceEdge(local, _planet.RadiusMeters, _faceEdgeMarginMeters))
            return _allFeatures;

        return _index.TryGetValue(centerRegion, out var candidates)
            ? candidates
            : ReadOnlySpan<RiftValleyFeature>.Empty;
    }
}
