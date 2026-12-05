namespace MineIT.WorldGeneration.Planet.Archetypes;

using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Planet.Types;

public sealed record PlanetArchetypeAttributes(
    ElevationAttributes Elevation,
    ClimateAttributes Climate,
    HydrologyAttributes Hydrology,
    ChemistryAttributes Chemistry,
    GeologyAttributes Geology,
    AtmosphereAttributes Atmosphere,
    BiologyAttributes Biology,
    PhysicsAttributes Physics);

public sealed record ElevationAttributes(
    float BaseHeightBias,
    float TerrainRoughness,
    float MountainStrength,
    float BasinStrength,
    float ContinentalHeightVariation,
    float LandmassCoherence);

public sealed record ClimateAttributes(
    float BareBaseTemperatureC,
    float AtmosphereGreenhouseDeltaC,
    PlanetThermalClass ThermalClass,
    float TemperatureVariation,
    float LatitudeTemperatureStrength,
    float ElevationCoolingStrength,
    float RegionalTemperatureNoise)
{
    public float BaseTemperatureC => BareBaseTemperatureC + AtmosphereGreenhouseDeltaC;
}

public sealed record HydrologyAttributes(
    float WaterPresence,
    float MoistureLevel,
    float RainfallStrength,
    float EvaporationStrength,
    float IcePotential,
    float LiquidStability);

public sealed record ChemistryAttributes(
    float CarbonRichness,
    float SulphurRichness,
    float SaltRichness,
    float ChemicalReactivity,
    float ToxicityPotential);

public sealed record GeologyAttributes(
    float MetalRichness,
    float SilicaRichness,
    float RadioactivePotential,
    float Volcanism,
    float CrustComplexity,
    GeologyPlanetAgeBand AgeBand,
    double PlanetAgeGa);

public sealed record AtmosphereAttributes(
    float OxygenLevel,
    float TectonicActivity,
    float AtmosphericDensity);

public sealed record BiologyAttributes(
    float BiosphereVigor,
    float LifeFeasibility,
    float PhotosyntheticCoverage);

public sealed record PhysicsAttributes(
    float GravityG,
    float EscapeVelocityKmS);
