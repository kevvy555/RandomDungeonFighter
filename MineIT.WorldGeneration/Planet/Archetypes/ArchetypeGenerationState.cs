using MineIT.WorldGeneration.Planet.Derived;

namespace MineIT.WorldGeneration.Planet.Archetypes;

using MineIT.WorldGeneration.Planet.Derived;

public sealed class ArchetypeGenerationState
{
    public double PlanetAgeGa { get; set; }

    public PlanetThermalClass ThermalClass { get; set; }

    public float BaseTemperatureC { get; set; }

    public double RadiusKm { get; set; }

    public string OrbitZone { get; set; } = string.Empty;

    public double PlanetVolatileBias { get; set; }

    public double PlanetCarbonBias { get; set; }

    public double PlanetSulphurBias { get; set; }

    public float LiquidAmount { get; set; }

    public float BiosphereVigor { get; set; }

    public float Volcanism { get; set; }

    public float SulphurAbundance { get; set; }

    public float CarbonAbundance { get; set; }

    public float BaseHeightBias { get; set; }

    public float ContinentalHeightVariation { get; set; }

    public float LandmassCoherence { get; set; } = 50f;

    public float TerrainRoughness { get; set; }

    public float BasinStrength { get; set; }

    public float DensityGcm3 { get; set; }

    public float InternalHeatPotential { get; set; }

    public float MetalRichness { get; set; }

    public float AtmosphericDensity { get; set; }

    public float SilicaRichness { get; set; } = 50f;

    public float RadioactivePotential { get; set; } = 50f;

    public float SaltRichness { get; set; } = 50f;

    public float PlanetSize { get; set; }

    public float TectonicActivity { get; set; }

    public float CrustThickness { get; set; }

    public float CrustComplexity { get; set; }

    public float MountainStrength { get; set; }

    public float ChemicalReactivity { get; set; }

    public float ToxicityPotential { get; set; }

    public float EvaporationStrength { get; set; }

    public float MoistureLevel { get; set; }

    public float RainfallStrength { get; set; }

    public float BasinFillScale { get; set; }

    public float TemperatureVariation { get; set; }

    public float ElevationCoolingStrength { get; set; }

    public float LatitudeTemperatureStrength { get; set; }

    public float RegionalTemperatureNoise { get; set; }

    public float LifeFeasibility { get; set; }

    public float PhotosyntheticCoverage { get; set; }

    public float OxygenLevel { get; set; }

    public float AtmosphereGreenhouseDeltaC { get; set; }

    public float GravityG { get; set; }

    public float EscapeVelocityKmS { get; set; }

    public GeologyPlanetAgeBand GeologyAgeBand { get; set; }

    public float LiquidStability { get; set; }

    public float IcePotential { get; set; }

    public float ProvisionalSeaLevel { get; set; }
}
