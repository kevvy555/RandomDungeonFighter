using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Terrain.Hydrology.Inland;

public interface IInlandHydrologyProvider
{
    InlandHydrologySample Sample(SurfaceSampleRequest request, double terrainHeightMeters);

    /// <summary>
    /// Ensures hydro region tiles covering the local bounds are built before parallel sampling.
    /// </summary>
    void WarmRegionsForLocalBounds(
        CubeSphereFaceId face,
        double minLocalXMeters,
        double maxLocalXMeters,
        double minLocalZMeters,
        double maxLocalZMeters);
}
