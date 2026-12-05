using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Planet.Definition;

public static class PlanetDefinitionClimateExtensions
{
    public static PlanetDefinition WithClimateEnvelope(this PlanetDefinition planet) =>
        planet with { ClimateEnvelope = PlanetClimateEnvelopeBuilder.Build(planet) };
}
