using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Features.Catalog;

internal sealed class DeterministicElevationFeatureCatalog : IElevationFeatureCatalog
{
    private readonly IMountainRangeFeatureProvider _mountains;
    private readonly IRiftValleyFeatureProvider _rifts;
    private readonly IBasinFeatureProvider _basins;

    internal DeterministicElevationFeatureCatalog(
        IMountainRangeFeatureProvider mountains,
        IRiftValleyFeatureProvider rifts,
        IBasinFeatureProvider basins)
    {
        _mountains = mountains;
        _rifts = rifts;
        _basins = basins;
    }

    public IMountainRangeFeatureProvider Mountains => _mountains;

    public IRiftValleyFeatureProvider Rifts => _rifts;

    public IBasinFeatureProvider Basins => _basins;

    public void WarmRegionsForLocalBounds(
        CubeSphereFaceId face,
        double minLocalXMeters,
        double maxLocalXMeters,
        double minLocalZMeters,
        double maxLocalZMeters)
    {
        if (_mountains is DeterministicMountainRangeFeatureProvider deterministicMountains)
        {
            deterministicMountains.WarmRegionsForLocalBounds(
                face,
                minLocalXMeters,
                maxLocalXMeters,
                minLocalZMeters,
                maxLocalZMeters);
        }

        if (_basins is DeterministicBasinFeatureProvider deterministicBasins)
        {
            deterministicBasins.WarmRegionsForLocalBounds(
                face,
                minLocalXMeters,
                maxLocalXMeters,
                minLocalZMeters,
                maxLocalZMeters);
        }
    }
}
