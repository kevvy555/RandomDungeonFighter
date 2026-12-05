
namespace MineIT.WorldGeneration.Terrain.Features.Shared;

internal static class ArchetypeBiomeParameters
{
    private const double HillsOfRemainingMin = 0.10d;
    private const double HillsOfRemainingMax = 0.90d;
    private const double ForestAffinityBase = 0.50d;
    private const double WetlandMoistureBase = 0.60d;

    public static double ResolveBaseHillsOfRemainingLandFraction(PlanetDefinition planet) =>
        PlanetTypeGameplayMapping.ResolveBranch(planet.PlanetType) switch
        {
            PlanetGameplayBranch.VolcanicRocky => 0.35d,
            PlanetGameplayBranch.Cryogenic => 0.25d,
            PlanetGameplayBranch.HabitableTemperate => 0.25d,
            _ => 0.45d,
        };

    public static double ResolveTargetPlainsLandFraction(PlanetDefinition planet)
    {
        var mountainFraction = MountainRangeArchetypeParameters.ResolveMountainLandFraction(planet);
        var basePlains = 1d - mountainFraction
            - ((1d - mountainFraction) * ResolveBaseHillsOfRemainingLandFraction(planet));

        var elevation = planet.GenerationProfile.Elevation;
        var targetPlains = basePlains
            + Lerp(+0.12d, -0.12d, elevation.TerrainRoughness)
            + Lerp(+0.08d, -0.08d, elevation.BaseHeightBias)
            + Lerp(+0.05d, -0.05d, elevation.ContinentalHeightVariation);

        return Math.Clamp(targetPlains, 0.25d, 0.85d);
    }

    public static double ResolveHillsOfRemainingLandFraction(PlanetDefinition planet)
    {
        var mountainFraction = MountainRangeArchetypeParameters.ResolveMountainLandFraction(planet);
        var targetPlains = ResolveTargetPlainsLandFraction(planet);
        var nonMountainFraction = Math.Max(1d - mountainFraction, 0.01d);
        return Math.Clamp(
            1d - (targetPlains / nonMountainFraction),
            HillsOfRemainingMin,
            HillsOfRemainingMax);
    }

    public static double ResolveForestAffinityThreshold(PlanetDefinition planet)
    {
        var attrs = planet.ArchetypeAttributes;
        var liquidAmount = attrs.Hydrology.WaterPresence * 100f;
        var photosyntheticCoverage = attrs.Biology.PhotosyntheticCoverage * 100f;
        var forestAffinity = ForestAffinityBase
            - ((liquidAmount / 100d) * 0.06d)
            - ((photosyntheticCoverage / 100d) * 0.08d);
        return Math.Clamp(forestAffinity, 0.15d, 0.70d);
    }

    public static double ResolveWetlandMoistureThreshold(PlanetDefinition planet)
    {
        var liquidAmount = planet.ArchetypeAttributes.Hydrology.WaterPresence * 100f;
        var wetlandMoisture = WetlandMoistureBase - ((liquidAmount / 100d) * 0.05d);
        return Math.Clamp(wetlandMoisture, 0.35d, 0.85d);
    }

    private static double Lerp(double min, double max, float t) =>
        min + ((max - min) * Math.Clamp(t, 0f, 1f));
}
