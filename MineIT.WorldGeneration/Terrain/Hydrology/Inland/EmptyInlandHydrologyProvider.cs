using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Terrain.Hydrology.Inland;

public sealed class EmptyInlandHydrologyProvider : IInlandHydrologyProvider
{
    public static EmptyInlandHydrologyProvider Instance { get; } = new();

    public InlandHydrologySample Sample(SurfaceSampleRequest request, double terrainHeightMeters) =>
        InlandHydrologySample.None;

    public void WarmRegionsForLocalBounds(
        CubeSphereFaceId face,
        double minLocalXMeters,
        double maxLocalXMeters,
        double minLocalZMeters,
        double maxLocalZMeters)
    {
    }
}
