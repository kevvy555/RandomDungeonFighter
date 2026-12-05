using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.SolarSystem;

public static class StarSystemSectorScanner
{
    public static StarSystemSectorScanResult ScanSector(
        GalaxyRecord galaxy,
        GenerationContentCatalog catalog,
        int regionX,
        int regionY,
        int regionZ)
    {
        ArgumentNullException.ThrowIfNull(galaxy);
        ArgumentNullException.ThrowIfNull(catalog);

        var galaxySectorSeed = SeedDerivation.DeriveGalaxySectorSeed(galaxy.Seed, regionX, regionY, regionZ);
        var systemCount = RollSystemCount(galaxy, catalog, galaxySectorSeed);
        var systems = new List<StarSystemSummaryRecord>(systemCount);

        for (var systemIndex = 0; systemIndex < systemCount; systemIndex++)
        {
            var systemSeed = SeedDerivation.DeriveStarSystemSeed(galaxySectorSeed, systemIndex);
            systems.Add(new StarSystemSummaryRecord(
                StarSystemId: BuildStarSystemId(galaxy.GalaxyId, regionX, regionY, regionZ, systemIndex),
                Seed: systemSeed,
                RegionX: regionX,
                RegionY: regionY,
                RegionZ: regionZ,
                SystemIndex: systemIndex));
        }

        return new StarSystemSectorScanResult(regionX, regionY, regionZ, systems);
    }

    internal static int RollSystemCount(
        GalaxyRecord galaxy,
        GenerationContentCatalog catalog,
        int galaxySectorSeed)
    {
        var maxSystems = Math.Clamp((int)Math.Round(galaxy.SectorCount / 400d), 3, 12);
        var tables = catalog.SolarSystem;
        var truncatedWeights = TruncateWeightTable(tables.SystemCountWeights, maxSystems);
        var rollUnit = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(galaxySectorSeed, "system-count"));
        var outcome = truncatedWeights.Outcomes[DeterministicRng.WeightedPick(truncatedWeights, rollUnit)];
        return int.Parse(outcome);
    }

    internal static WeightTable TruncateWeightTable(WeightTable baseWeights, int maxIndex)
    {
        var truncatedEntries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < baseWeights.Outcomes.Count; i++)
        {
            var outcome = baseWeights.Outcomes[i];
            if (!int.TryParse(outcome, out var count) || count > maxIndex)
                continue;

            truncatedEntries[outcome] = baseWeights.Weights[i];
        }

        if (truncatedEntries.Count == 0)
            truncatedEntries["0"] = 1;

        return new WeightTable(truncatedEntries);
    }

    internal static string BuildStarSystemId(
        string galaxyId,
        int regionX,
        int regionY,
        int regionZ,
        int systemIndex) =>
        $"system-{galaxyId}-{regionX}-{regionY}-{regionZ}-{systemIndex}";

    internal static string BuildSectorId(
        string galaxyId,
        int regionX,
        int regionY,
        int regionZ) =>
        $"{galaxyId}-region-{regionX}-{regionY}-{regionZ}";
}
