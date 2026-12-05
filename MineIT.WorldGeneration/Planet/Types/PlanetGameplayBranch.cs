namespace MineIT.WorldGeneration.Planet.Types;

/// <summary>
/// Legacy four-way gameplay tuning bucket for elevation, hydrology, and biome tables.
/// Narrative <see cref="PlanetType"/> maps to one branch via <see cref="PlanetTypeGameplayMapping"/>.
/// </summary>
public enum PlanetGameplayBranch
{
    VolcanicRocky,
    HabitableTemperate,
    Cryogenic,
    Water,
    StandardRocky,
}
