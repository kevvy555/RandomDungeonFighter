using MineIT.WorldGeneration.SolarSystem;

namespace MineIT.WorldGeneration.Planet.Archetypes;

public static class PlanetArchetypeScenarioPresets
{
    public const int TesterPlanetSeed = 9001;

    public const double TesterDefaultRadiusKm = 6_371d;

    public const double TesterDefaultSystemAgeGa = 4.5d;

    public static PlanetArchetypeScenario HabitableTemperateTesterBaseline() =>
        new(
            CreateHeader(TesterDefaultRadiusKm),
            CreateSystem(TesterDefaultSystemAgeGa),
            TesterPlanetSeed,
            CreateDefaultOverrides());

    public static PlanetHeaderRecord CreateHeader(double radiusKm) =>
        new(
            PlanetId: "tester-planet",
            DisplayName: "Planet Generation Tester",
            PlanetSeed: TesterPlanetSeed,
            OrbitIndex: 2,
            OrbitDistanceAU: 1.0,
            Eccentricity: 0.02,
            OrbitZone: "Habitable",
            PlanetTypeHint: "Rocky",
            BodyKind: "RockyPlanet",
            RadiusKm: radiusKm,
            RotationHours: 24,
            PlanetVolatileBias: 0.05,
            PlanetCarbonBias: 0.0,
            PlanetSulphurBias: 0.0);

    public static StarSystemRecord CreateSystem(double starSystemAgeGa) =>
        new(
            StarSystemId: "tester-system",
            Name: "Tester Reach",
            NameStem: "Tester",
            Seed: 42,
            GenerationVersion: 22,
            GalaxyId: "tester-galaxy",
            SectorId: "tester-galaxy-region-0-0-0",
            RegionX: 0,
            RegionY: 0,
            RegionZ: 0,
            StarCount: 1,
            PrimaryStar: new StarRecord("YellowStar", 1.0),
            AgeBand: "Mature",
            StarSystemAgeGa: starSystemAgeGa,
            FrostLineAu: 2.5,
            StarSystemType: "Standard",
            PlanetCount: 1,
            HasAsteroidBelt: false,
            HasHabitableZone: true,
            ResourceBiasLabel: "Normal",
            ResourceBias: 0.5,
            Planets: [],
            AsteroidBelts: []);

    private static ArchetypePreDerivedOverrides CreateDefaultOverrides() =>
        new()
        {
            BiosphereVigor = 55f,
            SulphurAbundance = 10f,
            CarbonAbundance = 25f,
            MetalRichness = 45f,
            AtmosphericDensity = 55f,
            DensityGcm3 = 5.5f,
        };
}
