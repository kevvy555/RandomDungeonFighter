using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Planet.Types;

namespace MineIT.WorldGeneration.Planet.Profiles.Tuning;

public sealed record PlanetTemperatureBranchTuning(
    double TargetPoleOffsetBelowEquatorC,
    double MaxPoleCoolingScale);

public static class PlanetTemperatureTuning
{
    public const double MaxPoleCoolingC = 60d;

    public static PlanetTemperatureBranchTuning ForThermalClass(PlanetThermalClass thermalClass) =>
        thermalClass switch
        {
            PlanetThermalClass.Cold => new PlanetTemperatureBranchTuning(20d, 0.6d),
            PlanetThermalClass.Hot => new PlanetTemperatureBranchTuning(30d, 0.7d),
            _ => new PlanetTemperatureBranchTuning(40d, 1.0d),
        };

    public static PlanetTemperatureBranchTuning ForPlanetType(PlanetType planetType) =>
        ForGameplayBranch(PlanetTypeGameplayMapping.ResolveBranch(planetType));

    public static PlanetTemperatureBranchTuning ForGameplayBranch(PlanetGameplayBranch branch) =>
        branch switch
        {
            PlanetGameplayBranch.HabitableTemperate => new PlanetTemperatureBranchTuning(40d, 1.0d),
            PlanetGameplayBranch.Water => new PlanetTemperatureBranchTuning(25d, 0.75d),
            PlanetGameplayBranch.VolcanicRocky => new PlanetTemperatureBranchTuning(35d, 0.7d),
            PlanetGameplayBranch.Cryogenic => new PlanetTemperatureBranchTuning(18d, 0.6d),
            _ => new PlanetTemperatureBranchTuning(30d, 0.85d),
        };
}
