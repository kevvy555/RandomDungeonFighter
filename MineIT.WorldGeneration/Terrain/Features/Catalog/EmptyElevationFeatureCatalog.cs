using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Features.Catalog;

internal sealed class EmptyMountainRangeFeatureProvider : IMountainRangeFeatureProvider
{
    public static EmptyMountainRangeFeatureProvider Instance { get; } = new();

    public IReadOnlyList<MountainRangeFeature> GetNearbyMountainRanges(SurfaceSampleRequest request) => [];

    public IReadOnlyList<MountainRangeFeature> GetAllMountainRanges() => [];
}

internal sealed class EmptyRiftValleyFeatureProvider : IRiftValleyFeatureProvider
{
    public static EmptyRiftValleyFeatureProvider Instance { get; } = new();

    public IReadOnlyList<RiftValleyFeature> GetNearbyRiftValleys(SurfaceSampleRequest request) => [];

    public IReadOnlyList<RiftValleyFeature> GetAllRiftValleys() => [];
}

internal sealed class EmptyBasinFeatureProvider : IBasinFeatureProvider
{
    public static EmptyBasinFeatureProvider Instance { get; } = new();

    public IReadOnlyList<BasinFeature> GetNearbyBasins(SurfaceSampleRequest request) => [];
}

public sealed class EmptyElevationFeatureCatalog : IElevationFeatureCatalog
{
    public static EmptyElevationFeatureCatalog Instance { get; } = new();

    public IMountainRangeFeatureProvider Mountains => EmptyMountainRangeFeatureProvider.Instance;

    public IRiftValleyFeatureProvider Rifts => EmptyRiftValleyFeatureProvider.Instance;

    public IBasinFeatureProvider Basins => EmptyBasinFeatureProvider.Instance;
    public void WarmRegionsForLocalBounds(
        CubeSphereFaceId face,
        double minLocalXMeters,
        double maxLocalXMeters,
        double minLocalZMeters,
        double maxLocalZMeters)
    {
    }
}
