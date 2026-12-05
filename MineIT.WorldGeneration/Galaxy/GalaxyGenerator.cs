using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Generation;
using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Galaxy;

public static class GalaxyGenerator
{
    public static GalaxyRecord Create(
        int galaxySeed,
        UniverseRecord universe,
        GenerationContentCatalog catalog,
        int sectorX,
        int sectorY,
        int sectorZ,
        int galaxyIndex,
        GalaxyCreateOptions? options = null,
        GalaxyGenerationTuning? tuning = null)
    {
        ArgumentNullException.ThrowIfNull(universe);
        ArgumentNullException.ThrowIfNull(catalog);

        var tables = catalog.Galaxy;
        var galaxyType = DeterministicRng.WeightedPickOutcome(
            tables.GalaxyTypeWeights,
            SeedDerivation.DeriveSubSeed(galaxySeed, "galaxy-core"));
        var ageBand = DeterministicRng.WeightedPickOutcome(
            tables.AgeBandWeights,
            SeedDerivation.DeriveSubSeed(galaxySeed, "galaxy-age-band"));

        var ageBandRange = ResolveAgeBand(ageBand, catalog.Universe.AgeBandRangesGa);
        var galaxyAgeGa = Math.Clamp(
            DeterministicRng.Uniform(
                ageBandRange.Min,
                ageBandRange.Max,
                SeedDerivation.DeriveSubSeed(galaxySeed, "galaxy-age")),
            0.1,
            universe.UniverseAgeGa);

        var diameterRange = ResolveDiameterRange(galaxyType, tables.TypeDiameterLightYearsRanges);
        var diameterLightYears = DeterministicRng.Uniform(
            diameterRange.Min,
            diameterRange.Max,
            SeedDerivation.DeriveSubSeed(galaxySeed, "galaxy-diameter"));

        var sectorCountRoll = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(galaxySeed, "galaxy-sector-count"));
        var sectorCount = (int)Math.Round(Lerp(
            tables.SectorCountRange.Min,
            tables.SectorCountRange.Max,
            sectorCountRoll));

        var habitabilityBias = DeterministicRng.Uniform(
            tables.HabitabilityBiasRange.Min,
            tables.HabitabilityBiasRange.Max,
            SeedDerivation.DeriveSubSeed(galaxySeed, "habitability-bias"));

        var galaxyRoll = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(galaxySeed, "volatile-richness"));
        var galaxyRollOrganic = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(galaxySeed, "organic-richness"));
        var galaxyRollReactive = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(galaxySeed, "reactive-richness"));

        var blend = tuning?.RichnessBlendFactor ?? tables.RichnessBlendFactor;
        var volatileRichness = Clamp01(Lerp(universe.CosmicVolatileSeed, galaxyRoll, blend));
        var organicRichness = Clamp01(Lerp(universe.CosmicChemistryBaseline, galaxyRollOrganic, blend));
        var reactiveRichness = Clamp01(Lerp(1d - universe.CosmicChemistryBaseline, galaxyRollReactive, blend));

        return new GalaxyRecord(
            GalaxyId: options?.GalaxyId
                ?? GalaxySectorScanner.BuildGalaxyId(universe.Seed, sectorX, sectorY, sectorZ, galaxyIndex),
            Seed: galaxySeed,
            GenerationVersion: GenerationVersion.Current,
            Name: options?.Name ?? GalaxyNameGenerator.Generate(
                galaxySeed,
                tables.GalaxyNamePrefixes,
                tables.GalaxyNameCores,
                tables.GalaxyNameSuffixes),
            GalaxyType: galaxyType,
            AgeBand: ageBand,
            GalaxyAgeGa: galaxyAgeGa,
            DiameterLightYears: diameterLightYears,
            SectorCount: Math.Max(1, sectorCount),
            VolatileRichness: volatileRichness,
            OrganicRichness: organicRichness,
            ReactiveRichness: reactiveRichness,
            HabitabilityBias: habitabilityBias);
    }

    private static RollRange ResolveAgeBand(
        string ageBand,
        IReadOnlyDictionary<string, RollRange> ageBandRangesGa)
    {
        if (ageBandRangesGa.TryGetValue(ageBand, out var range))
            return range;

        throw new InvalidOperationException($"Missing age band range for '{ageBand}'.");
    }

    private static RollRange ResolveDiameterRange(
        string galaxyType,
        IReadOnlyDictionary<string, RollRange> typeDiameterRanges)
    {
        if (typeDiameterRanges.TryGetValue(galaxyType, out var range))
            return range;

        throw new InvalidOperationException($"Missing diameter range for galaxy type '{galaxyType}'.");
    }

    private static double Lerp(double from, double to, double t) => from + ((to - from) * t);

    private static double Clamp01(double value) => Math.Clamp(value, 0d, 1d);
}
