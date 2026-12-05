namespace MineIT.WorldGeneration.Planet.Derived;

public readonly record struct HydrologyDerivedInputs(
    PlanetThermalClass ThermalClass,
    float BaseTemperatureC,
    float LiquidAmount,
    float AtmosphericDensity);

public readonly record struct HydrologyDerivedProperties(
    float EvaporationStrength,
    float MoistureLevel,
    float RainfallStrength,
    float BasinFillScale);
