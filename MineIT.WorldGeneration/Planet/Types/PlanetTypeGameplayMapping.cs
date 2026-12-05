namespace MineIT.WorldGeneration.Planet.Types;

public static class PlanetTypeGameplayMapping
{
    public static PlanetGameplayBranch ResolveBranch(PlanetType planetType) =>
        planetType switch
        {
            PlanetType.VolcanicRockyPlanet
                or PlanetType.ToxicVolcanicPlanet
                or PlanetType.ChemicallyActivePlanet => PlanetGameplayBranch.VolcanicRocky,
            PlanetType.CryogenicWorld
                or PlanetType.CryogenicHydrocarbonWorld => PlanetGameplayBranch.Cryogenic,
            PlanetType.WaterWorld
                or PlanetType.BiologicalPlanet
                or PlanetType.WaterAlteredRockyPlanet
                or PlanetType.FormerOceanPlanet => PlanetGameplayBranch.Water,
            PlanetType.HabitableTemperateWorld => PlanetGameplayBranch.HabitableTemperate,
            _ => PlanetGameplayBranch.StandardRocky,
        };

    public static bool IsWaterWorldBranch(PlanetType planetType) =>
        ResolveBranch(planetType) == PlanetGameplayBranch.Water;

    public static bool IsVolcanicBranch(PlanetType planetType) =>
        ResolveBranch(planetType) == PlanetGameplayBranch.VolcanicRocky;

    public static bool IsCryogenicBranch(PlanetType planetType) =>
        ResolveBranch(planetType) == PlanetGameplayBranch.Cryogenic;
}
