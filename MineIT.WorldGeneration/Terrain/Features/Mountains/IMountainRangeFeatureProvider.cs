namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public interface IMountainRangeFeatureProvider
{
    IReadOnlyList<MountainRangeFeature> GetNearbyMountainRanges(SurfaceSampleRequest request);

    IReadOnlyList<MountainRangeFeature> GetAllMountainRanges();
}
