using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Galaxy;

public sealed record PlayerHomeSelection(
    int SectorX,
    int SectorY,
    int SectorZ,
    int GalaxyIndex,
    GalaxyRecord Galaxy);

public static class PlayerHomeSelector
{
    private const int SectorCoordinateSpan = 256;

    public static PlayerHomeSelection Select(
        UniverseRecord universe,
        GenerationContentCatalog catalog,
        GalaxyGenerationTuning? galaxyTuning = null)
    {
        ArgumentNullException.ThrowIfNull(universe);
        ArgumentNullException.ThrowIfNull(catalog);

        var homeSeed = SeedDerivation.DeriveSubSeed(universe.Seed, "player-home");
        var sectorX = MapCoordinate(homeSeed, "home-sector-x");
        var sectorY = MapCoordinate(SeedDerivation.DeriveSubSeed(homeSeed, "home-sector-y"), "home-sector-y");
        var sectorZ = MapCoordinate(SeedDerivation.DeriveSubSeed(homeSeed, "home-sector-z"), "home-sector-z");

        var sectorSeed = SeedDerivation.DeriveUniverseSectorSeed(universe.Seed, sectorX, sectorY, sectorZ);
        var galaxyIndex = SelectNonEmptyGalaxyIndex(universe, catalog, sectorSeed, homeSeed);
        var galaxySeed = SeedDerivation.DeriveGalaxySeed(sectorSeed, galaxyIndex);
        var galaxy = GalaxyGenerator.Create(
            galaxySeed,
            universe,
            catalog,
            sectorX,
            sectorY,
            sectorZ,
            galaxyIndex,
            tuning: galaxyTuning);

        return new PlayerHomeSelection(sectorX, sectorY, sectorZ, galaxyIndex, galaxy);
    }

    private static int SelectNonEmptyGalaxyIndex(
        UniverseRecord universe,
        GenerationContentCatalog catalog,
        int sectorSeed,
        int homeSeed)
    {
        var galaxyCount = GalaxySectorScanner.RollGalaxyCount(universe, catalog, sectorSeed);
        if (galaxyCount <= 0)
            return 0;

        var rollUnit = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(homeSeed, "home-galaxy-index"));
        return Math.Min((int)Math.Floor(rollUnit * galaxyCount), galaxyCount - 1);
    }

    private static int MapCoordinate(int seed, string domain)
    {
        var unit = DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(seed, domain));
        return (int)Math.Floor(unit * SectorCoordinateSpan);
    }
}
