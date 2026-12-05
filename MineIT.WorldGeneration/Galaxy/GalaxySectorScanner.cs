using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Galaxy;

public static class GalaxySectorScanner
{
    public static GalaxySectorScanResult ScanSector(
        UniverseRecord universe,
        GenerationContentCatalog catalog,
        int sectorX,
        int sectorY,
        int sectorZ)
    {
        ArgumentNullException.ThrowIfNull(universe);
        ArgumentNullException.ThrowIfNull(catalog);

        var sectorSeed = SeedDerivation.DeriveUniverseSectorSeed(universe.Seed, sectorX, sectorY, sectorZ);
        var galaxyCount = RollGalaxyCount(universe, catalog, sectorSeed);
        var galaxies = new List<GalaxySummaryRecord>(galaxyCount);

        for (var galaxyIndex = 0; galaxyIndex < galaxyCount; galaxyIndex++)
        {
            var galaxySeed = SeedDerivation.DeriveGalaxySeed(sectorSeed, galaxyIndex);
            galaxies.Add(new GalaxySummaryRecord(
                GalaxyId: BuildGalaxyId(universe.Seed, sectorX, sectorY, sectorZ, galaxyIndex),
                Seed: galaxySeed,
                SectorX: sectorX,
                SectorY: sectorY,
                SectorZ: sectorZ,
                GalaxyIndex: galaxyIndex));
        }

        return new GalaxySectorScanResult(sectorX, sectorY, sectorZ, galaxies);
    }

    internal static int RollGalaxyCount(
        UniverseRecord universe,
        GenerationContentCatalog catalog,
        int sectorSeed)
    {
        var tables = catalog.Galaxy;
        if (!tables.SectorGalaxyCountBySizeClass.TryGetValue(universe.SizeClass, out var baseWeights))
            baseWeights = tables.SectorGalaxyCountWeights;

        var scaledWeights = ScaleWeightsByGalaxyCountBias(baseWeights, universe.GalaxyCountBias);
        var rollUnit = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(sectorSeed, "sector-galaxy-count"));
        var outcome = scaledWeights.Outcomes[DeterministicRng.WeightedPick(scaledWeights, rollUnit)];
        return int.Parse(outcome);
    }

    internal static WeightTable ScaleWeightsByGalaxyCountBias(WeightTable baseWeights, double galaxyCountBias)
    {
        var scale = Lerp(0.5, 1.5, galaxyCountBias);
        var scaledEntries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < baseWeights.Outcomes.Count; i++)
        {
            var outcome = baseWeights.Outcomes[i];
            var weight = baseWeights.Weights[i];
            if (outcome == "0")
                scaledEntries[outcome] = (int)Math.Max(1, Math.Round(weight / scale));
            else
                scaledEntries[outcome] = (int)Math.Max(1, Math.Round(weight * scale));
        }

        return new WeightTable(scaledEntries);
    }

    internal static string BuildGalaxyId(
        int universeSeed,
        int sectorX,
        int sectorY,
        int sectorZ,
        int galaxyIndex) =>
        $"galaxy-{universeSeed}-{sectorX}-{sectorY}-{sectorZ}-{galaxyIndex}";

    private static double Lerp(double min, double max, double t) => min + ((max - min) * t);
}
