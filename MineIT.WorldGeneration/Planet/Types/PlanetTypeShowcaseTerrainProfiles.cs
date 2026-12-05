using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Planet.Types;

internal static class PlanetTypeShowcaseTerrainProfiles
{
    private const double MaxMountainRangeFrequency = 0.55d;

    internal static PlanetTerrainProfile Apply(PlanetType planetType, PlanetTerrainProfile profile)
    {
        if (planetType != PlanetType.SuperRidgeWorld)
            return profile;

        return profile with
        {
            MountainAmplitudeMeters = TerrainTuning.MountainAmplitudeMaxMeters,
            MountainRangeFrequency = MaxMountainRangeFrequency,
        };
    }
}
