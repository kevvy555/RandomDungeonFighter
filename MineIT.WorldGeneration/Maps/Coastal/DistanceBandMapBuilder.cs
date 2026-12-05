using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Maps.Coastal;

public static class DistanceBandMapBuilder
{
    public static DistanceBandMap Build(PlanetDefinition planet, int samplesPerFace)
    {
        ArgumentNullException.ThrowIfNull(planet);
        _ = samplesPerFace;

        if (!planet.ResolvedFeatureFlags.EnableOceanOpenWater)
            return DistanceBandMap.Empty;

        if (!OpenOceanSupportEvaluator.SupportsOpenOcean(planet))
            return DistanceBandMap.Empty;

        var grid = ShorelineDistanceTransformBuilder.Build(
            planet,
            CoastalBandMapTuning.GridCellsPerFaceEdge,
            CoastalBandMapTuning.FaceUvExtent);

        return DistanceBandMap.FromGrid(grid);
    }
}
