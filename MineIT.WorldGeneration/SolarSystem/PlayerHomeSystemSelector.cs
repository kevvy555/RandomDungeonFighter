using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.SolarSystem;

public sealed record PlayerHomeSystemSelection(
    PlayerHomeSelection Home,
    StarSystemRecord StarSystem);

public static class PlayerHomeSystemSelector
{
    public static PlayerHomeSystemSelection Select(
        UniverseRecord universe,
        GenerationContentCatalog catalog,
        GalaxyGenerationTuning? galaxyTuning = null)
    {
        var home = PlayerHomeSelector.Select(universe, catalog, galaxyTuning);
        var homeSeed = SeedDerivation.DeriveSubSeed(universe.Seed, "player-home");
        var regionSpan = ComputeGalaxyRegionSpan(home.Galaxy.SectorCount);
        var regionX = MapGalaxyRegionCoordinate(homeSeed, "home-galaxy-region-x", regionSpan);
        var regionY = MapGalaxyRegionCoordinate(
            SeedDerivation.DeriveSubSeed(homeSeed, "home-galaxy-region-y"),
            "home-galaxy-region-y",
            regionSpan);
        var regionZ = MapGalaxyRegionCoordinate(
            SeedDerivation.DeriveSubSeed(homeSeed, "home-galaxy-region-z"),
            "home-galaxy-region-z",
            regionSpan);

        var scan = StarSystemSectorScanner.ScanSector(home.Galaxy, catalog, regionX, regionY, regionZ);
        var summary = scan.Systems.Count == 0
            ? CreateFallbackSummary(home.Galaxy, regionX, regionY, regionZ)
            : scan.Systems[SelectSystemIndex(scan.Systems.Count, homeSeed)];
        var starSystem = StarSystemGenerator.Create(
            summary.Seed,
            universe,
            home.Galaxy,
            catalog,
            regionX,
            regionY,
            regionZ,
            summary.SystemIndex);

        return new PlayerHomeSystemSelection(home, starSystem);
    }

    private static StarSystemSummaryRecord CreateFallbackSummary(
        GalaxyRecord galaxy,
        int regionX,
        int regionY,
        int regionZ)
    {
        var galaxySectorSeed = SeedDerivation.DeriveGalaxySectorSeed(galaxy.Seed, regionX, regionY, regionZ);
        return new StarSystemSummaryRecord(
            StarSystemId: StarSystemSectorScanner.BuildStarSystemId(galaxy.GalaxyId, regionX, regionY, regionZ, 0),
            Seed: SeedDerivation.DeriveStarSystemSeed(galaxySectorSeed, 0),
            RegionX: regionX,
            RegionY: regionY,
            RegionZ: regionZ,
            SystemIndex: 0);
    }

    internal static int ComputeGalaxyRegionSpan(int sectorCount) =>
        Math.Max(1, (int)Math.Ceiling(Math.Pow(Math.Max(1, sectorCount), 1.0 / 3.0)));

    private static int SelectSystemIndex(int systemCount, int homeSeed)
    {
        if (systemCount <= 1)
            return 0;

        var rollUnit = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(homeSeed, "home-system-index"));
        return Math.Min((int)Math.Floor(rollUnit * systemCount), systemCount - 1);
    }

    private static int MapGalaxyRegionCoordinate(int seed, string domain, int span)
    {
        var unit = DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(seed, domain));
        return (int)Math.Floor(unit * span);
    }
}
