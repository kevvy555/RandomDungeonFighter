namespace MineIT.WorldGeneration.Planet.Archetypes;

public interface IPlanetArchetypeSource
{
    PlanetArchetypeAttributes Generate(int planetSeed);
}
