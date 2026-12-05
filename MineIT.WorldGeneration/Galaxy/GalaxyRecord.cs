namespace MineIT.WorldGeneration.Galaxy;

public sealed record GalaxySummaryRecord(
    string GalaxyId,
    int Seed,
    int SectorX,
    int SectorY,
    int SectorZ,
    int GalaxyIndex,
    Generation.DiscoveryState DiscoveryState = Generation.DiscoveryState.Detected);

public sealed record GalaxySectorScanResult(
    int SectorX,
    int SectorY,
    int SectorZ,
    IReadOnlyList<GalaxySummaryRecord> Galaxies);

public sealed record GalaxyRecord(
    string GalaxyId,
    int Seed,
    int GenerationVersion,
    string Name,
    string GalaxyType,
    string AgeBand,
    double GalaxyAgeGa,
    double DiameterLightYears,
    int SectorCount,
    double VolatileRichness,
    double OrganicRichness,
    double ReactiveRichness,
    double HabitabilityBias,
    Generation.DiscoveryState DiscoveryState = Generation.DiscoveryState.Explored);
