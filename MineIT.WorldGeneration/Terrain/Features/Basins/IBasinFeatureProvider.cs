namespace MineIT.WorldGeneration.Terrain.Features.Basins;

public interface IBasinFeatureProvider
{
    IReadOnlyList<BasinFeature> GetNearbyBasins(SurfaceSampleRequest request);
}
