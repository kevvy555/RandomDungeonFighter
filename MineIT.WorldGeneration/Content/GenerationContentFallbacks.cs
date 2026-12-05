using MineIT.WorldGeneration.Generation.Tables;

namespace MineIT.WorldGeneration.Content;

public static class GenerationContentFallbacks
{
    public static UniverseGenerationTables CreateMinimalUniverseTables() =>
        new()
        {
            UniverseNamePrefixes = ["Astra", "Omni"],
            UniverseNameMiddles = ["ion", "ara"],
            UniverseNameSuffixes = ["Continuum", "Creation", ""],
            AgeRangeWeights = new WeightTable(new Dictionary<string, int> { ["Mature"] = 1 }),
            SizeClassWeights = new WeightTable(new Dictionary<string, int> { ["Medium"] = 1 }),
            AgeBandRangesGa = new Dictionary<string, RollRange>
            {
                ["Young"] = new RollRange(0.1, 5.0),
                ["Mature"] = new RollRange(5.0, 14.0),
                ["Ancient"] = new RollRange(14.0, 50.0),
                ["Dying"] = new RollRange(50.0, 100.0),
            },
            SizeClassVolatilityModifiers = new Dictionary<string, double>(),
            AgeVolatileModifiers = new Dictionary<string, double>(),
            AgeChemistryModifiers = new Dictionary<string, double>(),
            VolatilityBaseRange = new RollRange(0, 1),
            GalaxyCountBiasRange = new RollRange(0, 1),
            GalaxyGroupCountRanges = new Dictionary<string, RollRange>
            {
                ["Medium"] = new RollRange(5, 20),
            },
        };

    public static PlanetRollTables CreateMinimalPlanetRollTables() =>
        new()
        {
            ConstrainedBranches =
            [
                new PlanetConstrainedBranchEntry("Hydrology.LiquidAmount", "ThermalClass=Cold", new RollRange(25, 55), "PlanetVolatileBias", 0.20),
                new PlanetConstrainedBranchEntry("Hydrology.LiquidAmount", "ThermalClass=Temperate", new RollRange(35, 95), "PlanetVolatileBias", 0.35),
                new PlanetConstrainedBranchEntry("Hydrology.LiquidAmount", "ThermalClass=Hot", new RollRange(0, 20), "PlanetVolatileBias", 0.20),
                new PlanetConstrainedBranchEntry("Biology.BiosphereVigor", "ThermalClass=Temperate", new RollRange(0, 100)),
                new PlanetConstrainedBranchEntry("Geology.Volcanism", "ThermalClass=Cold", new RollRange(0, 25), "OrbitZoneVolcanism", 0.15),
                new PlanetConstrainedBranchEntry("Geology.Volcanism", "ThermalClass=Temperate", new RollRange(0, 45), "OrbitZoneVolcanism", 0.15),
                new PlanetConstrainedBranchEntry("Geology.Volcanism", "ThermalClass=Hot,LiquidAmount<DryHot", new RollRange(0, 35), "OrbitZoneVolcanism", 0.25),
                new PlanetConstrainedBranchEntry("Geology.Volcanism", "ThermalClass=Hot,LiquidAmount>=DryHot", new RollRange(50, 100), "OrbitZoneVolcanism", 0.25),
                new PlanetConstrainedBranchEntry("Chemistry.SulphurAbundance", "ThermalClass=Hot", new RollRange(25, 100), "PlanetSulphurBias", 0.30),
                new PlanetConstrainedBranchEntry("Chemistry.SulphurAbundance", "ThermalClass=Temperate", new RollRange(0, 35), "PlanetSulphurBias", 0.20),
                new PlanetConstrainedBranchEntry("Chemistry.CarbonAbundance", "ThermalClass=Cold,HydrocarbonBand", new RollRange(0, 65), "PlanetCarbonBias", 0.20),
                new PlanetConstrainedBranchEntry("Chemistry.CarbonAbundance", "ThermalClass=Cold", new RollRange(0, 25), "PlanetCarbonBias", 0.20),
                new PlanetConstrainedBranchEntry("Chemistry.CarbonAbundance", "ThermalClass=Hot", new RollRange(0, 30), "PlanetCarbonBias", 0.20),
                new PlanetConstrainedBranchEntry("Chemistry.CarbonAbundance", "ThermalClass=Temperate", new RollRange(0, 90), "PlanetCarbonBias", 0.35),
            ],
            RandomRolls =
            [
                new PlanetRandomRollTableEntry("Elevation.BaseHeightBias", new RollRange(0, 100)),
                new PlanetRandomRollTableEntry("Elevation.ContinentalHeightVariation", new RollRange(0, 100)),
                new PlanetRandomRollTableEntry("Elevation.TerrainRoughness", new RollRange(0, 100)),
                new PlanetRandomRollTableEntry("Elevation.BasinStrength", new RollRange(0, 100)),
                new PlanetRandomRollTableEntry("Elevation.LandmassCoherence", new RollRange(0, 100)),
                new PlanetRandomRollTableEntry("Geology.DensityGcm3", new RollRange(0.5, 8.0)),
                new PlanetRandomRollTableEntry("Geology.InternalHeatPotential", new RollRange(0, 100)),
                new PlanetRandomRollTableEntry("Geology.MetalRichness", new RollRange(0, 100)),
                new PlanetRandomRollTableEntry("Atmosphere.AtmosphericDensity", new RollRange(0, 100)),
            ],
        };

    public static GalaxyGenerationTables CreateMinimalGalaxyTables() =>
        new()
        {
            GalaxyNamePrefixes = ["Vor", "Kel"],
            GalaxyNameCores = ["ara", "ion"],
            GalaxyNameSuffixes = ["Spiral", "Reach", ""],
            GalaxyTypeWeights = new WeightTable(new Dictionary<string, int> { ["Spiral"] = 1 }),
            SectorGalaxyCountWeights = new WeightTable(new Dictionary<string, int> { ["1"] = 1 }),
            AgeBandWeights = new WeightTable(new Dictionary<string, int> { ["Mature"] = 1 }),
            TypeDiameterLightYearsRanges = new Dictionary<string, RollRange>
            {
                ["Spiral"] = new RollRange(10000, 120000),
            },
            SectorGalaxyCountBySizeClass = new Dictionary<string, WeightTable>
            {
                ["Medium"] = new WeightTable(new Dictionary<string, int> { ["1"] = 1 }),
            },
            SectorCountRange = new RollRange(10, 10000),
            HabitabilityBiasRange = new RollRange(0.25, 0.85),
        };

    public static SolarSystemGenerationTables CreateMinimalSolarSystemTables() =>
        new()
        {
            SystemNamePrefixes = ["Vor", "Kel"],
            SystemNameMiddles = ["eth", "aris"],
            SystemNameSuffixes = ["Reach", "Prime", ""],
            StarCount = 1,
            SystemAgeBandWeights = new WeightTable(new Dictionary<string, int> { ["Mature"] = 1 }),
            GalaxyAgeBandSystemAgeBias = new Dictionary<string, IReadOnlyDictionary<string, double>>
            {
                ["Mature"] = new Dictionary<string, double> { ["Mature"] = 1.0 },
            },
            StarSystemTypeWeights = new WeightTable(new Dictionary<string, int> { ["Standard"] = 1 }),
            GalaxyAgeBandSystemTypeModifiers = new Dictionary<string, IReadOnlyDictionary<string, double>>
            {
                ["Mature"] = new Dictionary<string, double> { ["Standard"] = 1.0 },
            },
            StarSystemTypePlanetCountRanges = new Dictionary<string, RollRange>
            {
                ["Standard"] = new RollRange(4, 8),
            },
            SystemCountWeights = new WeightTable(new Dictionary<string, int>
            {
                ["0"] = 5,
                ["1"] = 15,
                ["2"] = 25,
                ["3"] = 25,
                ["4"] = 15,
            }),
            ResourceBiasWeights = new WeightTable(new Dictionary<string, int> { ["Normal"] = 1 }),
            ResourceBiasNormByOutcome = new Dictionary<string, double> { ["Normal"] = 0.5 },
            PrimaryStarTypeWeightsByGalaxyAgeBand = new Dictionary<string, WeightTable>
            {
                ["Mature"] = new WeightTable(new Dictionary<string, int> { ["YellowStar"] = 1 }),
            },
            UniverseAgeRangeStarModifiers = new Dictionary<string, IReadOnlyDictionary<string, double>>
            {
                ["Mature"] = new Dictionary<string, double> { ["YellowStar"] = 1.0 },
            },
            StarSystemTypeStarModifiers = new Dictionary<string, IReadOnlyDictionary<string, double>>
            {
                ["Default"] = new Dictionary<string, double> { ["YellowStar"] = 1.0 },
            },
            StarLuminositySolarUnits = new Dictionary<string, double> { ["YellowStar"] = 1.0 },
            StarSystemTypeVolatileModifiers = new Dictionary<string, double>(),
            StarSystemTypeCarbonModifiers = new Dictionary<string, double>(),
            StarSystemTypeSulphurModifiers = new Dictionary<string, double>(),
            OrbitZoneVolatileModifiers = new Dictionary<string, double>(),
            OrbitZoneCarbonModifiers = new Dictionary<string, double>(),
            OrbitZoneSulphurModifiers = new Dictionary<string, double>(),
            PlanetTypeHintVolatileModifiers = new Dictionary<string, double>(),
            PlanetTypeHintCarbonModifiers = new Dictionary<string, double>(),
            PlanetTypeHintSulphurModifiers = new Dictionary<string, double>(),
            RadiusKmRangesByPlanetTypeHint = new Dictionary<string, RollRange>
            {
                ["Rocky"] = new RollRange(1500, 9000),
            },
            InnerFloorScaleBySystemType = new Dictionary<string, double>(),
            OuterCapScaleBySystemType = new Dictionary<string, double>(),
            AsteroidBeltCountWeights = new WeightTable(new Dictionary<string, int> { ["0"] = 1 }),
            DefaultEccentricityRange = new RollRange(0.02, 0.08),
            HighEccentricityRange = new RollRange(0.08, 0.35),
            HighEccentricitySystemTypes = ["InnerRocky", "Hostile"],
            RotationSpinRatioRange = new RollRange(0.2, 2.5),
            RotationHoursRange = new RollRange(4, 10000),
        };
}
