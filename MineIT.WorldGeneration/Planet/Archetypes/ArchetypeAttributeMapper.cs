namespace MineIT.WorldGeneration.Planet.Archetypes;

public static class ArchetypeAttributeMapper
{
    public static PlanetArchetypeAttributes ToAttributes(ArchetypeGenerationState state) =>
        new(
            Elevation: new ElevationAttributes(
                BaseHeightBias: state.BaseHeightBias / 100f,
                TerrainRoughness: state.TerrainRoughness / 100f,
                MountainStrength: state.MountainStrength / 100f,
                BasinStrength: state.BasinStrength / 100f,
                ContinentalHeightVariation: state.ContinentalHeightVariation / 100f,
                LandmassCoherence: state.LandmassCoherence / 100f),
            Climate: new ClimateAttributes(
                BareBaseTemperatureC: state.BaseTemperatureC,
                AtmosphereGreenhouseDeltaC: state.AtmosphereGreenhouseDeltaC,
                ThermalClass: state.ThermalClass,
                TemperatureVariation: state.TemperatureVariation / 100f,
                LatitudeTemperatureStrength: state.LatitudeTemperatureStrength / 100f,
                ElevationCoolingStrength: state.ElevationCoolingStrength / 100f,
                RegionalTemperatureNoise: state.RegionalTemperatureNoise / 100f),
            Hydrology: new HydrologyAttributes(
                WaterPresence: state.LiquidAmount / 100f,
                MoistureLevel: state.MoistureLevel / 100f,
                RainfallStrength: state.RainfallStrength / 100f,
                EvaporationStrength: state.EvaporationStrength / 100f,
                IcePotential: state.IcePotential,
                LiquidStability: state.LiquidStability),
            Chemistry: new ChemistryAttributes(
                CarbonRichness: state.CarbonAbundance / 100f,
                SulphurRichness: state.SulphurAbundance / 100f,
                SaltRichness: state.SaltRichness / 100f,
                ChemicalReactivity: state.ChemicalReactivity / 100f,
                ToxicityPotential: state.ToxicityPotential / 100f),
            Geology: new GeologyAttributes(
                MetalRichness: state.MetalRichness / 100f,
                SilicaRichness: state.SilicaRichness / 100f,
                RadioactivePotential: state.RadioactivePotential / 100f,
                Volcanism: state.Volcanism / 100f,
                CrustComplexity: state.CrustComplexity / 100f,
                AgeBand: state.GeologyAgeBand,
                PlanetAgeGa: state.PlanetAgeGa),
            Atmosphere: new AtmosphereAttributes(
                OxygenLevel: state.OxygenLevel / 100f,
                TectonicActivity: state.TectonicActivity / 100f,
                AtmosphericDensity: state.AtmosphericDensity / 100f),
            Biology: new BiologyAttributes(
                BiosphereVigor: state.BiosphereVigor / 100f,
                LifeFeasibility: state.LifeFeasibility / 100f,
                PhotosyntheticCoverage: state.PhotosyntheticCoverage / 100f),
            Physics: new PhysicsAttributes(
                GravityG: state.GravityG,
                EscapeVelocityKmS: state.EscapeVelocityKmS));
}
