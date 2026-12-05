namespace MineIT.WorldGeneration.Planet.Profiles;

public sealed record PlanetGenerationProfile(
    PlanetType PlanetType,
    string DisplayName,
    ElevationGenerationProfile Elevation,
    TemperatureGenerationProfile Temperature,
    MoistureGenerationProfile Moisture,
    PlanetChemistryProfile Chemistry,
    PlanetGeologyProfile Geology);

public sealed record ElevationGenerationProfile(
    float BaseHeightBias,
    float TerrainRoughness,
    float MountainStrength,
    float BasinStrength,
    float SeaLevel,
    float ContinentalHeightVariation,
    float LandmassCoherence);

public sealed record TemperatureGenerationProfile(
    float BaseTemperatureC,
    float AtmosphereGreenhouseDeltaC,
    float TemperatureVariation,
    float LatitudeTemperatureStrength,
    float ElevationCoolingStrength,
    float RegionalTemperatureNoise);

public sealed record MoistureGenerationProfile(
    float WaterPresence,
    float MoistureLevel,
    float RainfallStrength,
    float EvaporationStrength,
    float IcePotential,
    float LiquidStability,
    float BasinFillScale);

public sealed record PlanetChemistryProfile(
    float CarbonRichness,
    float SulphurRichness,
    float SaltRichness,
    float ChemicalReactivity,
    float ToxicityPotential);

public sealed record PlanetGeologyProfile(
    float MetalRichness,
    float SilicaRichness,
    float RadioactivePotential,
    float Volcanism,
    float CrustComplexity);
