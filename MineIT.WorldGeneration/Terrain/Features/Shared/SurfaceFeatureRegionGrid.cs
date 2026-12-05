
namespace MineIT.WorldGeneration.Terrain.Features.Shared;

public readonly record struct SurfaceFeatureRegionIndex(
    CubeSphereFaceId Face,
    int RegionX,
    int RegionZ);

public sealed class SurfaceFeatureRegionGrid
{
    /// <summary>
    /// Matches <see cref="SurfaceFeatureLabelCollector"/> mountain influence margin.
    /// </summary>
    public const double FeatureInfluenceMargin = 1.08d;

    public SurfaceFeatureRegionGrid(double regionSizeMeters, double planetRadiusMeters)
    {
        if (regionSizeMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(regionSizeMeters));

        RegionSizeMeters = regionSizeMeters;
        _halfFaceEdgeMeters = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters);
    }

    public double RegionSizeMeters { get; }

    private readonly double _halfFaceEdgeMeters;

    public SurfaceFeatureRegionIndex GetRegionIndex(SurfaceFeatureLocalCoordinates local)
    {
        var regionX = (int)Math.Floor((local.LocalXMeters + _halfFaceEdgeMeters) / RegionSizeMeters);
        var regionZ = (int)Math.Floor((local.LocalZMeters + _halfFaceEdgeMeters) / RegionSizeMeters);
        return new SurfaceFeatureRegionIndex(local.Face, regionX, regionZ);
    }

    public IEnumerable<SurfaceFeatureRegionIndex> EnumerateNeighboringRegions(SurfaceFeatureRegionIndex center)
    {
        for (var dz = -1; dz <= 1; dz++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                yield return new SurfaceFeatureRegionIndex(
                    center.Face,
                    center.RegionX + dx,
                    center.RegionZ + dz);
            }
        }
    }

    public static int ComputeRegionReach(double influenceMeters, double regionSizeMeters) =>
        Math.Max(1, (int)Math.Ceiling((influenceMeters * FeatureInfluenceMargin) / Math.Max(regionSizeMeters, 1d)));

    public static bool IsWithinRegionReach(
        SurfaceFeatureRegionIndex featureRegion,
        SurfaceFeatureRegionIndex queryRegion,
        int reachRegions) =>
        featureRegion.Face == queryRegion.Face
        && Math.Abs(featureRegion.RegionX - queryRegion.RegionX) <= reachRegions
        && Math.Abs(featureRegion.RegionZ - queryRegion.RegionZ) <= reachRegions;

    public IEnumerable<SurfaceFeatureRegionIndex> EnumerateAllRegions()
    {
        var regionsPerSide = Math.Max(1, (int)Math.Ceiling((_halfFaceEdgeMeters * 2d) / RegionSizeMeters));
        for (var face = 0; face < 6; face++)
        {
            for (var regionZ = 0; regionZ < regionsPerSide; regionZ++)
            {
                for (var regionX = 0; regionX < regionsPerSide; regionX++)
                    yield return new SurfaceFeatureRegionIndex((CubeSphereFaceId)face, regionX, regionZ);
            }
        }
    }

    public static int ComputeRegionSeed(int planetSeed, int generatorVersion, SurfaceFeatureRegionIndex region)
    {
        unchecked
        {
            var hash = planetSeed;
            hash = (hash * 397) ^ generatorVersion;
            hash = (hash * 397) ^ (int)region.Face;
            hash = (hash * 397) ^ region.RegionX;
            hash = (hash * 397) ^ region.RegionZ;
            return hash;
        }
    }

    public static double NextUnitRandom(ref int seed)
    {
        unchecked
        {
            seed = (seed * 1664525) + 1013904223;
            var normalized = (uint)seed / (double)uint.MaxValue;
            return normalized;
        }
    }
}
