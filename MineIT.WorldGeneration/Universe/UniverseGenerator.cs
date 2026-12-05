using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Generation;
using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.Universe;

public static class UniverseGenerator
{
    public static UniverseRecord Create(
        int universeSeed,
        GenerationContentCatalog catalog,
        UniverseCreateOptions? options = null,
        UniverseGenerationTuning? tuning = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var tables = catalog.Universe;
        var defaultMetallicity = tuning?.DefaultMetallicity ?? UniverseGenerationTuning.Default.DefaultMetallicity;

        var ageRange = ResolveChoice(
            options?.AgeRange,
            tables.AgeRangeWeights,
            SeedDerivation.DeriveSubSeed(universeSeed, "age-range"));
        var sizeClass = ResolveChoice(
            options?.SizeClass,
            tables.SizeClassWeights,
            SeedDerivation.DeriveSubSeed(universeSeed, "size-class"));

        var ageBand = ResolveAgeBand(ageRange, tables.AgeBandRangesGa);
        var universeAgeGa = DeterministicRng.Uniform(
            ageBand.Min,
            ageBand.Max,
            SeedDerivation.DeriveSubSeed(universeSeed, "universe-age"));

        var galaxyCountBias = DeterministicRng.Uniform(
            tables.GalaxyCountBiasRange.Min,
            tables.GalaxyCountBiasRange.Max,
            SeedDerivation.DeriveSubSeed(universeSeed, "galaxy-count-bias"));

        var volatilityBase = DeterministicRng.Uniform(
            tables.VolatilityBaseRange.Min,
            tables.VolatilityBaseRange.Max,
            SeedDerivation.DeriveSubSeed(universeSeed, "volatility"));

        var sizeClassVolatilityModifier = ResolveModifier(
            sizeClass,
            tables.SizeClassVolatilityModifiers);
        var volatility = Clamp01(volatilityBase + sizeClassVolatilityModifier);

        var ageVolatileModifier = ResolveModifier(ageRange, tables.AgeVolatileModifiers);
        var cosmicVolatileSeed = Clamp01(volatility + ageVolatileModifier);

        var ageChemistryModifier = ResolveModifier(ageRange, tables.AgeChemistryModifiers);
        var cosmicChemistryBaseline = Clamp01(defaultMetallicity + ageChemistryModifier);

        var galaxyGroupCountRange = ResolveGalaxyGroupCountRange(sizeClass, tables.GalaxyGroupCountRanges);
        var galaxyGroupCount = (int)Math.Round(DeterministicRng.Uniform(
            galaxyGroupCountRange.Min,
            galaxyGroupCountRange.Max,
            SeedDerivation.DeriveSubSeed(universeSeed, "galaxy-group-count")));

        return new UniverseRecord(
            UniverseId: options?.UniverseId ?? $"universe-{universeSeed}",
            Seed: universeSeed,
            GenerationVersion: GenerationVersion.Current,
            Name: options?.Name ?? UniverseNameGenerator.Generate(
                universeSeed,
                tables.UniverseNamePrefixes,
                tables.UniverseNameMiddles,
                tables.UniverseNameSuffixes),
            AgeRange: ageRange,
            UniverseAgeGa: universeAgeGa,
            SizeClass: sizeClass,
            GalaxyGroupCount: Math.Max(1, galaxyGroupCount),
            GalaxyCountBias: galaxyCountBias,
            Volatility: volatility,
            CosmicVolatileSeed: cosmicVolatileSeed,
            CosmicChemistryBaseline: cosmicChemistryBaseline);
    }

    private static string ResolveChoice(
        string? playerChoice,
        WeightTable weights,
        int subSeed)
    {
        if (!string.IsNullOrWhiteSpace(playerChoice))
            return playerChoice;

        return DeterministicRng.WeightedPickOutcome(weights, subSeed);
    }

    private static RollRange ResolveAgeBand(
        string ageRange,
        IReadOnlyDictionary<string, RollRange> ageBandRangesGa)
    {
        if (ageBandRangesGa.TryGetValue(ageRange, out var range))
            return range;

        throw new InvalidOperationException($"Missing age band range for '{ageRange}'.");
    }

    private static RollRange ResolveGalaxyGroupCountRange(
        string sizeClass,
        IReadOnlyDictionary<string, RollRange> galaxyGroupCountRanges)
    {
        if (galaxyGroupCountRanges.TryGetValue(sizeClass, out var range))
            return range;

        throw new InvalidOperationException($"Missing galaxy group count range for '{sizeClass}'.");
    }

    private static double ResolveModifier(
        string key,
        IReadOnlyDictionary<string, double> modifiers) =>
        modifiers.TryGetValue(key, out var modifier) ? modifier : 0d;

    private static double Clamp01(double value) => Math.Clamp(value, 0d, 1d);
}
