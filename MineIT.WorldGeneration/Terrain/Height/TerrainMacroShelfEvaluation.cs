
namespace MineIT.WorldGeneration.Terrain.Height;

internal static class TerrainMacroShelfEvaluation
{
    private const double ShelfGradientSampleSpacingMeters = 2_000d;

    internal static double EvaluateMacroShelfGradient(PlanetDefinition planet, Vector3D unitDirection)
    {
        var address = CubeSphereProjection.FromUnitSphere(unitDirection);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);
        var center = TerrainHeightEvaluation.EvaluateMacroPlacementHeightMeters(planet, unitDirection);

        var eastLocal = OffsetLocal(local, ShelfGradientSampleSpacingMeters, 0d);
        var westLocal = OffsetLocal(local, -ShelfGradientSampleSpacingMeters, 0d);
        var northLocal = OffsetLocal(local, 0d, ShelfGradientSampleSpacingMeters);
        var southLocal = OffsetLocal(local, 0d, -ShelfGradientSampleSpacingMeters);

        var east = SampleMacroAtLocal(planet, eastLocal);
        var west = SampleMacroAtLocal(planet, westLocal);
        var north = SampleMacroAtLocal(planet, northLocal);
        var south = SampleMacroAtLocal(planet, southLocal);

        var dhdx = (east - west) / (2d * ShelfGradientSampleSpacingMeters);
        var dhdz = (north - south) / (2d * ShelfGradientSampleSpacingMeters);
        return Math.Sqrt((dhdx * dhdx) + (dhdz * dhdz));
    }

    private static double SampleMacroAtLocal(PlanetDefinition planet, SurfaceFeatureLocalCoordinates local)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        return TerrainHeightEvaluation.EvaluateMacroPlacementHeightMeters(planet, unitDirection);
    }

    private static SurfaceFeatureLocalCoordinates OffsetLocal(
        SurfaceFeatureLocalCoordinates local,
        double eastMeters,
        double northMeters) =>
        new(local.Face, local.LocalXMeters + eastMeters, local.LocalZMeters + northMeters);
}
