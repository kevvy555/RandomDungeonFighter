using MineIT.WorldGeneration.Maps.Coastal;

namespace MineIT.WorldGeneration.Planet.Definition;

public static class PlanetDefinitionMacroMapExtensions
{
    /// <summary>
    /// Bakes macro-scale coastal, distance, climate envelope, and moisture zone maps.
    /// Requires <see cref="PlanetTerrainProfile.SeaLevelMeters"/> to be calibrated first.
    /// </summary>
    public static PlanetDefinition WithMacroClimateMaps(this PlanetDefinition planet, int samplesPerFace)
    {
        ArgumentNullException.ThrowIfNull(planet);

        planet = planet with
        {
            CoastalBandMap = CoastalBandMapBuilder.Build(planet, samplesPerFace),
            DistanceBandMap = DistanceBandMapBuilder.Build(planet, samplesPerFace),
        };

        planet = planet.WithClimateEnvelope();
        return planet.WithMoistureZoneMap();
    }
}
