
namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

internal static class MountainPlacementSuitability
{
    private const double SlopeSampleSpacingMeters = 48d;
    private const double MinMountainLandClearanceMeters = 18d;

    public static bool RequiresDryLandMountainPlacement(PlanetDefinition planet) =>
        BasinPlacementSuitability.RequiresDryLandBasinPlacement(planet);

    public static bool IsSuitableMountainSite(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider existingMountains,
        SurfaceFeatureLocalCoordinates local,
        long? excludeFeatureId = null)
    {
        if (RequiresDryLandMountainPlacement(planet)
            && !BasinPlacementSuitability.IsOnDryLandAt(planet, local, existingMountains))
            return false;

        if (!IsAboveLandSurface(planet, local))
            return false;

        if (EstimatePreFeatureSlope(planet, existingMountains, local, excludeFeatureId) > ResolveMaxPlacementSlope(planet))
            return false;

        return true;
    }

    private static bool IsAboveLandSurface(PlanetDefinition planet, SurfaceFeatureLocalCoordinates local)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        var macroHeight = TerrainHeightEvaluation.EvaluateMacroPlacementHeightMeters(planet, unitDirection);
        return macroHeight >= planet.Terrain.Profile.SeaLevelMeters + MinMountainLandClearanceMeters;
    }

    private static double ResolveMaxPlacementSlope(PlanetDefinition planet) =>
        PlanetTypeGameplayMapping.ResolveBranch(planet.PlanetType) switch
        {
            PlanetGameplayBranch.VolcanicRocky => 0.38d,
            PlanetGameplayBranch.Cryogenic => 0.18d,
            _ => TerrainTuning.MaxMountainPlacementSlope,
        };

    public static double EstimatePreFeatureSlope(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceFeatureLocalCoordinates local,
        long? excludeFeatureId = null)
    {
        var spacing = SlopeSampleSpacingMeters;
        var east = SamplePreFeatureHeight(planet, mountainRanges, OffsetLocal(local, spacing, 0d), excludeFeatureId);
        var west = SamplePreFeatureHeight(planet, mountainRanges, OffsetLocal(local, -spacing, 0d), excludeFeatureId);
        var north = SamplePreFeatureHeight(planet, mountainRanges, OffsetLocal(local, 0d, spacing), excludeFeatureId);
        var south = SamplePreFeatureHeight(planet, mountainRanges, OffsetLocal(local, 0d, -spacing), excludeFeatureId);

        var dhdx = (east - west) / (2d * spacing);
        var dhdz = (north - south) / (2d * spacing);
        return Math.Sqrt((dhdx * dhdx) + (dhdz * dhdz));
    }

    private static double SamplePreFeatureHeight(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceFeatureLocalCoordinates local,
        long? excludeFeatureId)
    {
        var noise = EvaluateNoiseAt(planet, local);
        return noise.HeightMeters + EvaluateExistingFeatureMountainMeters(
            planet,
            mountainRanges,
            local,
            excludeFeatureId);
    }

    private static double EvaluateExistingFeatureMountainMeters(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceFeatureLocalCoordinates local,
        long? excludeFeatureId)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
        var request = new SurfaceSampleRequest(planet.PlanetId, address);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        return TerrainHeightEvaluation.EvaluateFeatureMountainContribution(
            planet,
            mountainRanges,
            request,
            unitDirection,
            local,
            excludeFeatureId).Meters;
    }

    private static TerrainNoiseLayerEvaluation EvaluateNoiseAt(
        PlanetDefinition planet,
        SurfaceFeatureLocalCoordinates local)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        return TerrainHeightEvaluation.EvaluateNoiseLayers(planet, unitDirection);
    }

    private static SurfaceFeatureLocalCoordinates OffsetLocal(
        SurfaceFeatureLocalCoordinates local,
        double eastMeters,
        double northMeters) =>
        new(local.Face, local.LocalXMeters + eastMeters, local.LocalZMeters + northMeters);
}
