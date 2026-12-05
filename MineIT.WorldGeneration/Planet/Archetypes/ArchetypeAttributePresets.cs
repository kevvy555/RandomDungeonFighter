using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Planet.Types;

namespace MineIT.WorldGeneration.Planet.Archetypes;

/// <summary>
/// Hand-authored archetype presets for tools and tests that bypass procedural Stage 1.0 rolls.
/// Values align with Stage 1.0 centroid vectors in planet-type-centroids.json.
/// </summary>
public static class ArchetypeAttributePresets
{
    public static PlanetArchetypeAttributes VolcanicRockyPlanet() => new(
        Elevation: new ElevationAttributes(0.55f, 0.85f, 0.90f, 0.45f, 0.35f, 0.40f),
        Climate: new ClimateAttributes(232f, 0f, PlanetThermalClass.Hot, 0.60f, 0.30f, 0.35f, 0.60f),
        Hydrology: new HydrologyAttributes(0.25f, 0.20f, 0.05f, 0.90f, 0.00f, 0.20f),
        Chemistry: new ChemistryAttributes(0.10f, 0.55f, 0.20f, 0.75f, 0.45f),
        Geology: new GeologyAttributes(0.65f, 0.45f, 0.50f, 0.75f, 0.70f, GeologyPlanetAgeBand.Mature, 4.5d),
        Atmosphere: new AtmosphereAttributes(0.04f, 0.80f, 0.35f),
        Biology: new BiologyAttributes(0.05f, 0.02f, 0.00f),
        Physics: new PhysicsAttributes(1.0f, 11.2f));

    public static PlanetArchetypeAttributes HabitableTemperateWorld() => new(
        Elevation: new ElevationAttributes(0.50f, 0.45f, 0.45f, 0.82f, 0.40f, 0.50f),
        Climate: new ClimateAttributes(136f, 0f, PlanetThermalClass.Temperate, 0.45f, 0.60f, 0.70f, 0.35f),
        Hydrology: new HydrologyAttributes(0.35f, 0.70f, 0.85f, 0.30f, 0.25f, 0.95f),
        Chemistry: new ChemistryAttributes(0.25f, 0.10f, 0.25f, 0.20f, 0.10f),
        Geology: new GeologyAttributes(0.45f, 0.50f, 0.50f, 0.15f, 0.40f, GeologyPlanetAgeBand.Mature, 4.5d),
        Atmosphere: new AtmosphereAttributes(0.55f, 0.35f, 0.55f),
        Biology: new BiologyAttributes(0.60f, 0.55f, 0.55f),
        Physics: new PhysicsAttributes(1.0f, 11.2f));

    public static PlanetArchetypeAttributes CryogenicWorld() => new(
        Elevation: new ElevationAttributes(0.45f, 0.55f, 0.40f, 0.70f, 0.30f, 0.45f),
        Climate: new ClimateAttributes(-140f, 0f, PlanetThermalClass.Cold, 0.50f, 0.50f, 0.40f, 0.30f),
        Hydrology: new HydrologyAttributes(0.45f, 0.10f, 0.00f, 0.00f, 0.95f, 0.30f),
        Chemistry: new ChemistryAttributes(0.10f, 0.25f, 0.10f, 0.35f, 0.10f),
        Geology: new GeologyAttributes(0.25f, 0.35f, 0.50f, 0.10f, 0.15f, GeologyPlanetAgeBand.Mature, 4.5d),
        Atmosphere: new AtmosphereAttributes(0.00f, 0.10f, 0.25f),
        Biology: new BiologyAttributes(0.05f, 0.00f, 0.00f),
        Physics: new PhysicsAttributes(1.0f, 11.2f));

    public static PlanetArchetypeAttributes WaterWorld() => new(
        Elevation: new ElevationAttributes(0.38f, 0.35f, 0.28f, 0.95f, 0.20f, 0.25f),
        Climate: new ClimateAttributes(136f, 0f, PlanetThermalClass.Temperate, 0.40f, 0.45f, 0.50f, 0.30f),
        Hydrology: new HydrologyAttributes(0.99f, 0.95f, 0.95f, 0.12f, 0.05f, 0.99f),
        Chemistry: new ChemistryAttributes(0.25f, 0.10f, 0.30f, 0.18f, 0.08f),
        Geology: new GeologyAttributes(0.25f, 0.40f, 0.50f, 0.10f, 0.35f, GeologyPlanetAgeBand.Mature, 4.5d),
        Atmosphere: new AtmosphereAttributes(0.50f, 0.25f, 0.55f),
        Biology: new BiologyAttributes(0.70f, 0.65f, 0.55f),
        Physics: new PhysicsAttributes(1.0f, 11.2f));

    public static PlanetArchetypeAttributes HabitableTemperateWorldWithCoherence(float landmassCoherence)
    {
        if (landmassCoherence is < 0f or > 1f)
            throw new ArgumentOutOfRangeException(nameof(landmassCoherence), landmassCoherence, "Landmass coherence must be between 0 and 1.");

        var baseAttributes = HabitableTemperateWorld();
        return baseAttributes with
        {
            Elevation = baseAttributes.Elevation with { LandmassCoherence = landmassCoherence },
        };
    }

    public static PlanetArchetypeAttributes HabitableTemperateWorldWithLayout(
        int liquidPercent,
        float landmassCoherence)
    {
        var attributes = HabitableTemperateWorldWithLiquidPercent(liquidPercent);
        if (landmassCoherence is < 0f or > 1f)
            throw new ArgumentOutOfRangeException(nameof(landmassCoherence), landmassCoherence, "Landmass coherence must be between 0 and 1.");

        return attributes with
        {
            Elevation = attributes.Elevation with { LandmassCoherence = landmassCoherence },
        };
    }

    public static float MapPlateSizeToTectonicActivity(int plateSize1to5)
    {
        if (plateSize1to5 is < 1 or > 5)
            throw new ArgumentOutOfRangeException(nameof(plateSize1to5), plateSize1to5, "Plate size must be between 1 and 5.");

        return (float)(0.90d - (((plateSize1to5 - 1) / 4d) * 0.78d));
    }

    public static PlanetArchetypeAttributes HabitableTemperateWorldWithPlateSize(int plateSize1to5)
    {
        var baseAttributes = HabitableTemperateWorld();
        return baseAttributes with
        {
            Atmosphere = baseAttributes.Atmosphere with
            {
                TectonicActivity = MapPlateSizeToTectonicActivity(plateSize1to5),
            },
        };
    }

    public static PlanetArchetypeAttributes ComposeTesterAttributes(
        int liquidPercent,
        int landCoherencePercent,
        int plateSize1to5,
        int baseHeightBiasPercent = 50,
        int basinStrengthPercent = 82,
        int continentalHeightVariationPercent = 40)
    {
        if (landCoherencePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(landCoherencePercent), landCoherencePercent, "Land coherence percent must be between 0 and 100.");

        ValidatePercent(baseHeightBiasPercent, nameof(baseHeightBiasPercent));
        ValidatePercent(basinStrengthPercent, nameof(basinStrengthPercent));
        ValidatePercent(continentalHeightVariationPercent, nameof(continentalHeightVariationPercent));

        var attributes = HabitableTemperateWorldWithLiquidPercent(liquidPercent);
        return attributes with
        {
            Elevation = attributes.Elevation with
            {
                LandmassCoherence = landCoherencePercent / 100f,
                BaseHeightBias = baseHeightBiasPercent / 100f,
                BasinStrength = basinStrengthPercent / 100f,
                ContinentalHeightVariation = continentalHeightVariationPercent / 100f,
            },
            Atmosphere = attributes.Atmosphere with
            {
                TectonicActivity = MapPlateSizeToTectonicActivity(plateSize1to5),
            },
        };
    }

    private static void ValidatePercent(int percent, string paramName)
    {
        if (percent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(paramName, percent, "Percent must be between 0 and 100.");
    }

    public static PlanetArchetypeAttributes HabitableTemperateWorldWithLiquidPercent(int liquidPercent)
    {
        if (liquidPercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(liquidPercent), liquidPercent, "Liquid percent must be between 0 and 100.");

        var baseAttributes = HabitableTemperateWorld();
        var liquidAmount = (float)liquidPercent;
        var derived = HydrologyDerivedPropertiesCalculator.Compute(
            new HydrologyDerivedInputs(
                baseAttributes.Climate.ThermalClass,
                baseAttributes.Climate.BaseTemperatureC,
                liquidAmount,
                baseAttributes.Atmosphere.AtmosphericDensity * 100f));

        var icePotential = Math.Clamp(liquidAmount * 0.05f / 100f, 0f, 0.25f);
        var liquidStability = Math.Clamp(0.40f + (liquidAmount * 0.006f), 0f, 1f);

        return baseAttributes with
        {
            Hydrology = new HydrologyAttributes(
                WaterPresence: liquidAmount / 100f,
                MoistureLevel: derived.MoistureLevel / 100f,
                RainfallStrength: derived.RainfallStrength / 100f,
                EvaporationStrength: derived.EvaporationStrength / 100f,
                IcePotential: icePotential,
                LiquidStability: liquidStability),
        };
    }

    public static PlanetArchetypeAttributes ForPlanetType(PlanetType planetType) =>
        planetType switch
        {
            PlanetType.VolcanicRockyPlanet => VolcanicRockyPlanet(),
            PlanetType.HabitableTemperateWorld => HabitableTemperateWorld(),
            PlanetType.CryogenicWorld => CryogenicWorld(),
            PlanetType.WaterWorld => WaterWorld(),
            _ => throw new ArgumentOutOfRangeException(nameof(planetType), planetType, null),
        };
}
