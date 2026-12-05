namespace MineIT.WorldGeneration.SolarSystem;

public sealed record StarRecord(
    string StarType,
    double LuminositySolarUnits);

public sealed record PlanetHeaderRecord(
    string PlanetId,
    string DisplayName,
    int PlanetSeed,
    int OrbitIndex,
    double OrbitDistanceAU,
    double Eccentricity,
    string OrbitZone,
    string PlanetTypeHint,
    string BodyKind,
    double RadiusKm,
    double RotationHours,
    double PlanetVolatileBias,
    double PlanetCarbonBias,
    double PlanetSulphurBias,
    string SizeClassHint = "Unknown",
    double OrbitalPhaseRadians = 0,
    double StaticMapAngleDegrees = 0,
    double OrbitalPeriodDays = 0,
    double PerihelionAU = 0,
    double AphelionAU = 0,
    double AxialTiltDegrees = 0,
    Generation.DiscoveryState DiscoveryState = Generation.DiscoveryState.Explored);

public sealed record AsteroidBeltRecord(
    int BeltIndex,
    double InnerOrbitAU,
    double OuterOrbitAU);

public sealed record StarSystemSummaryRecord(
    string StarSystemId,
    int Seed,
    int RegionX,
    int RegionY,
    int RegionZ,
    int SystemIndex,
    Generation.DiscoveryState DiscoveryState = Generation.DiscoveryState.Detected);

public sealed record StarSystemSectorScanResult(
    int RegionX,
    int RegionY,
    int RegionZ,
    IReadOnlyList<StarSystemSummaryRecord> Systems);

public sealed record StarSystemRecord(
    string StarSystemId,
    string Name,
    string NameStem,
    int Seed,
    int GenerationVersion,
    string GalaxyId,
    string SectorId,
    int RegionX,
    int RegionY,
    int RegionZ,
    int StarCount,
    StarRecord PrimaryStar,
    string AgeBand,
    double StarSystemAgeGa,
    double FrostLineAu,
    string StarSystemType,
    int PlanetCount,
    bool HasAsteroidBelt,
    bool HasHabitableZone,
    string ResourceBiasLabel,
    double ResourceBias,
    IReadOnlyList<PlanetHeaderRecord> Planets,
    IReadOnlyList<AsteroidBeltRecord> AsteroidBelts,
    Generation.DiscoveryState DiscoveryState = Generation.DiscoveryState.Explored);
