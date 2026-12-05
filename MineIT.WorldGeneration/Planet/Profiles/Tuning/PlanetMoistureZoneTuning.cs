using MineIT.WorldGeneration.Planet.Types;

namespace MineIT.WorldGeneration.Planet.Profiles.Tuning;

public sealed record PlanetMoistureZoneBranchTuning(
    double CoastPeakMoisture01,
    double CoastDecayKilometers,
    double InlandFloorScale);

public static class PlanetMoistureZoneTuning
{
    public static PlanetMoistureZoneBranchTuning ForPlanetType(PlanetType planetType) =>
        ForGameplayBranch(PlanetTypeGameplayMapping.ResolveBranch(planetType));

    public static PlanetMoistureZoneBranchTuning ForGameplayBranch(PlanetGameplayBranch branch) =>
        branch switch
        {
            PlanetGameplayBranch.HabitableTemperate => new PlanetMoistureZoneBranchTuning(0.92d, 1_200d, 1.0d),
            PlanetGameplayBranch.Water => new PlanetMoistureZoneBranchTuning(0.95d, 900d, 1.1d),
            PlanetGameplayBranch.VolcanicRocky => new PlanetMoistureZoneBranchTuning(0.55d, 600d, 0.55d),
            PlanetGameplayBranch.Cryogenic => new PlanetMoistureZoneBranchTuning(0.40d, 500d, 0.25d),
            _ => new PlanetMoistureZoneBranchTuning(0.70d, 800d, 0.75d),
        };
}
