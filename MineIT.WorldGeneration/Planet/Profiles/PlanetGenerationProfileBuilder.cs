namespace MineIT.WorldGeneration.Planet.Profiles;

using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Planet.Types;

public static class PlanetGenerationProfileBuilder
{
    public static PlanetGenerationProfile Build(PlanetArchetypeAttributes attributes, PlanetType planetType)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        var liquidAmount = attributes.Hydrology.WaterPresence * 100f;
        var basinFillScale = HydrologyDerivedPropertiesCalculator.ToRuntimeScalar(
            HydrologyDerivedPropertiesCalculator.ComputeBasinFillScale(liquidAmount));

        return new PlanetGenerationProfile(
            planetType,
            PlanetTypeCatalog.GetDisplayName(planetType),
            new ElevationGenerationProfile(
                attributes.Elevation.BaseHeightBias,
                attributes.Elevation.TerrainRoughness,
                attributes.Elevation.MountainStrength,
                attributes.Elevation.BasinStrength,
                ArchetypeSeaLevelHint.FromLiquidAmount(liquidAmount),
                attributes.Elevation.ContinentalHeightVariation,
                attributes.Elevation.LandmassCoherence),
            new TemperatureGenerationProfile(
                attributes.Climate.BareBaseTemperatureC,
                attributes.Climate.AtmosphereGreenhouseDeltaC,
                attributes.Climate.TemperatureVariation,
                attributes.Climate.LatitudeTemperatureStrength,
                attributes.Climate.ElevationCoolingStrength,
                attributes.Climate.RegionalTemperatureNoise),
            new MoistureGenerationProfile(
                attributes.Hydrology.WaterPresence,
                attributes.Hydrology.MoistureLevel,
                attributes.Hydrology.RainfallStrength,
                attributes.Hydrology.EvaporationStrength,
                attributes.Hydrology.IcePotential,
                attributes.Hydrology.LiquidStability,
                basinFillScale),
            new PlanetChemistryProfile(
                attributes.Chemistry.CarbonRichness,
                attributes.Chemistry.SulphurRichness,
                attributes.Chemistry.SaltRichness,
                attributes.Chemistry.ChemicalReactivity,
                attributes.Chemistry.ToxicityPotential),
            new PlanetGeologyProfile(
                attributes.Geology.MetalRichness,
                attributes.Geology.SilicaRichness,
                attributes.Geology.RadioactivePotential,
                attributes.Geology.Volcanism,
                attributes.Geology.CrustComplexity));
    }
}
