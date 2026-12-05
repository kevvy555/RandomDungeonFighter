using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Height;

namespace MineIT.WorldGeneration.Planet.Calibration;

internal static class PlanetLandHeightEvaluator
{
    public static double EvaluateRules1Through6(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog,
        CubeSphereSurfaceAddress address) =>
        SurfaceRules1Through6HeightEvaluator.Evaluate(planet, catalog, address);

    public static bool IsSubmergedForSeaLevelCalibration(
        double macroShelfHeightMeters,
        double seaLevelMeters,
        BasinHeightContributionResult basinContribution) =>
        macroShelfHeightMeters < seaLevelMeters && !basinContribution.InDepression;
}
