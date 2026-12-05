using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Features.Catalog;

/// <summary>
/// Stage 2a output: lazily built deterministic mountain ranges and basins for a planet.
/// See <see cref="ElevationFeatureCatalogBuilder"/> for construction.
/// </summary>
public interface IElevationFeatureCatalog
{
    IMountainRangeFeatureProvider Mountains { get; }

    IRiftValleyFeatureProvider Rifts { get; }

    IBasinFeatureProvider Basins { get; }

    /// <summary>
    /// Pre-builds feature regions overlapping the given local bounds on a cube face.
    /// Used by <see cref="Sampling.ProceduralSurfaceProvider.SampleGrid"/> before parallel sampling.
    /// </summary>
    void WarmRegionsForLocalBounds(
        CubeSphereFaceId face,
        double minLocalXMeters,
        double maxLocalXMeters,
        double minLocalZMeters,
        double maxLocalZMeters);
}
