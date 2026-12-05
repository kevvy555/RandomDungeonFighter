namespace MineIT.WorldGeneration.Planet.Derived;

/// <summary>
/// Stage 1.0 chain C — hydrology derived properties (archetype scale 0–100).
/// See Documentation/design/Generation/CelestialBodyGeneration/.../DerivedPropertyFormulas.md.
/// </summary>
public static class HydrologyDerivedPropertiesCalculator
{
    private const float RainfallMoistureThreshold = 20f;

    public static PlanetThermalClass InferThermalClass(float baseTemperatureC)
    {
        if (baseTemperatureC < -80f)
            return PlanetThermalClass.Cold;

        if (baseTemperatureC > 50f)
            return PlanetThermalClass.Hot;

        return PlanetThermalClass.Temperate;
    }

    public static HydrologyDerivedProperties Compute(HydrologyDerivedInputs inputs)
    {
        var liquidAmount = Math.Clamp(inputs.LiquidAmount, 0f, 100f);
        var atmosphericDensity = Math.Clamp(inputs.AtmosphericDensity, 0f, 100f);

        var evaporationStrength = ComputeEvaporationStrength(inputs.BaseTemperatureC, liquidAmount);
        var moistureLevel = ComputeMoistureLevel(
            inputs.ThermalClass,
            liquidAmount,
            evaporationStrength,
            atmosphericDensity);
        var rainfallStrength = ComputeRainfallStrength(
            inputs.ThermalClass,
            liquidAmount,
            moistureLevel);
        var basinFillScale = ComputeBasinFillScale(liquidAmount);

        return new HydrologyDerivedProperties(
            evaporationStrength,
            moistureLevel,
            rainfallStrength,
            basinFillScale);
    }

    public static float ComputeEvaporationStrength(float baseTemperatureC, float liquidAmount)
    {
        if (liquidAmount <= 0f)
            return 0f;

        var temperatureTerm = Math.Max(0f, baseTemperatureC + 80f);
        return Math.Clamp(temperatureTerm * 0.35f * (liquidAmount / 100f), 0f, 100f);
    }

    public static float ComputeMoistureLevel(
        PlanetThermalClass thermalClass,
        float liquidAmount,
        float evaporationStrength,
        float atmosphericDensity)
    {
        if (liquidAmount <= 0f)
            return 0f;

        if (thermalClass == PlanetThermalClass.Cold)
            return 0f;

        var retention = 100f - Math.Clamp(evaporationStrength, 0f, 100f);
        float rawMoisture;
        float atmoFactor;

        if (thermalClass == PlanetThermalClass.Hot)
        {
            rawMoisture = liquidAmount * 0.40f + retention * 0.20f;
            atmoFactor = Math.Clamp(atmosphericDensity / 40f, 0.10f, 1f);
        }
        else
        {
            rawMoisture = liquidAmount * 0.55f + retention * 0.25f;
            atmoFactor = Math.Clamp(atmosphericDensity / 50f, 0.15f, 1f);
        }

        return Math.Clamp(rawMoisture * atmoFactor, 0f, 100f);
    }

    public static float ComputeRainfallStrength(
        PlanetThermalClass thermalClass,
        float liquidAmount,
        float moistureLevel)
    {
        if (liquidAmount <= 0f || thermalClass == PlanetThermalClass.Cold)
            return 0f;

        if (moistureLevel < RainfallMoistureThreshold)
            return 0f;

        return Math.Clamp(moistureLevel * 0.70f + liquidAmount * 0.20f, 0f, 100f);
    }

    public static float ComputeBasinFillScale(float liquidAmount)
    {
        var liquidNorm = Math.Clamp(liquidAmount, 0f, 100f) / 100f;
        return Math.Clamp((0.25f + (liquidNorm * 0.75f)) * 100f, 0f, 100f);
    }

    public static float ToRuntimeScalar(float archetypeValue) =>
        Math.Clamp(archetypeValue, 0f, 100f) / 100f;
}
