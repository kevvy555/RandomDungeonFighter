using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Biomes;

namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public static class PlanetMountainElevationThreshold
{
    private const double MountainLandFractionScale = 2.5d;
    private const double NormalizedThresholdMin = 0.25d;
    private const double NormalizedThresholdMax = 0.85d;

    public static double ResolveMeters(PlanetDefinition planet)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var profile = planet.Terrain.Profile;
        var mountainLandFraction = MountainRangeArchetypeParameters.ResolveMountainLandFraction(planet);
        var normalizedThreshold = Math.Clamp(
            1d - (mountainLandFraction * MountainLandFractionScale),
            NormalizedThresholdMin,
            NormalizedThresholdMax);
        var referenceRange = LandformCalibrationScorer.ComputeReferenceRangeMeters(profile.ContinentalAmplitudeMeters);
        return profile.SeaLevelMeters + (normalizedThreshold * referenceRange);
    }
}
