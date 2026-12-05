using MineIT.WorldGeneration.Maps.Moisture;

namespace MineIT.WorldGeneration.Planet.Definition;

public static class PlanetDefinitionMoistureExtensions
{
    public static PlanetDefinition WithMoistureZoneMap(this PlanetDefinition planet) =>
        planet with { MoistureZoneMap = MoistureZoneMapBuilder.Build(planet, samplesPerFace: 0) };
}
