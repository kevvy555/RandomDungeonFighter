namespace MineIT.WorldGeneration.Terrain.Features.Rifts;

public interface IRiftValleyFeatureProvider
{
    IReadOnlyList<RiftValleyFeature> GetNearbyRiftValleys(SurfaceSampleRequest request);

    IReadOnlyList<RiftValleyFeature> GetAllRiftValleys();
}
