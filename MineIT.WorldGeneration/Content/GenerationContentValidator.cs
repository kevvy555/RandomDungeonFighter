using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Terrain.Biomes;

namespace MineIT.WorldGeneration.Content;

public static class GenerationContentValidator
{
    public static IReadOnlyList<GenerationContentValidationIssue> Validate(GenerationContentCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var issues = new List<GenerationContentValidationIssue>();
        ValidateWeightTable(catalog.Universe.SizeClassWeights, "universe-tables.json sizeClassWeights", issues);
        ValidateWeightTable(catalog.Universe.AgeRangeWeights, "universe-tables.json ageRangeWeights", issues);
        ValidateWeightTable(catalog.Galaxy.GalaxyTypeWeights, "galaxy-tables.json galaxyTypeWeights", issues);
        ValidateWeightTable(catalog.Galaxy.AgeBandWeights, "galaxy-tables.json ageBandWeights", issues);
        ValidateWeightTable(catalog.SolarSystem.StarSystemTypeWeights, "solar-system-tables.json starSystemTypeWeights", issues);
        ValidateCentroids(catalog.PlanetTypeCentroids, issues);
        ValidateSurfaceEnums(catalog.SurfaceEnums, issues);
        ValidateUniverseTables(catalog.Universe, issues);
        ValidateGalaxyTables(catalog.Galaxy, issues);
        ValidateSolarSystemTables(catalog.SolarSystem, issues);
        return issues;
    }

    private static void ValidateWeightTable(
        WeightTable table,
        string path,
        List<GenerationContentValidationIssue> issues)
    {
        if (table.Weights.Count == 0 || table.TotalWeight <= 0)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Weight table must contain positive total weight: '{path}'.",
                path));
            return;
        }

        if (table.Weights.Any(weight => weight < 0))
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Weight table contains negative entries: '{path}'.",
                path));
        }
    }

    private static void ValidateSurfaceEnums(
        SurfaceEnumMetadata surfaceEnums,
        List<GenerationContentValidationIssue> issues)
    {
        foreach (var landform in surfaceEnums.Landforms)
        {
            if (!Enum.TryParse<SurfaceLandform>(landform.Id, ignoreCase: false, out _))
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Unknown landform enum id '{landform.Id}'.",
                    "surface-enums.json landforms"));
            }
        }

        foreach (var biome in surfaceEnums.Biomes)
        {
            if (!Enum.TryParse<SurfaceBiome>(biome.Id, ignoreCase: false, out _))
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Unknown biome enum id '{biome.Id}'.",
                    "surface-enums.json biomes"));
            }
        }
    }

    private static void ValidateCentroids(
        PlanetTypeCentroids centroids,
        List<GenerationContentValidationIssue> issues)
    {
        foreach (var (planetTypeId, attributes) in centroids.CentroidsByPlanetType)
        {
            if (attributes.Count == 0)
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Planet type centroid '{planetTypeId}' is missing attributes.",
                    "planet-type-centroids.json"));
            }
        }
    }

    private static void ValidateUniverseTables(
        UniverseGenerationTables tables,
        List<GenerationContentValidationIssue> issues)
    {
        ValidateProceduralNameParts(
            tables.UniverseNamePrefixes,
            tables.UniverseNameMiddles,
            tables.UniverseNameSuffixes,
            prefixPath: "universe-tables.json universeNamePrefixes",
            middlePath: "universe-tables.json universeNameMiddles",
            suffixPath: "universe-tables.json universeNameSuffixes",
            issues);

        ValidateAgeBandRanges(tables.AgeBandRangesGa, issues);
    }

    private static void ValidateAgeBandRanges(
        IReadOnlyDictionary<string, RollRange> ageBandRangesGa,
        List<GenerationContentValidationIssue> issues)
    {
        if (ageBandRangesGa.Count == 0)
            return;

        var orderedBands = new[] { "Young", "Mature", "Ancient", "Dying" };
        for (var i = 0; i < orderedBands.Length; i++)
        {
            if (!ageBandRangesGa.TryGetValue(orderedBands[i], out var range))
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Missing age band range for '{orderedBands[i]}'.",
                    "universe-tables.json ageBandRangesGa"));
                continue;
            }

            if (range.Min >= range.Max)
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Age band '{orderedBands[i]}' must have min < max.",
                    "universe-tables.json ageBandRangesGa"));
            }

            if (i > 0
                && ageBandRangesGa.TryGetValue(orderedBands[i - 1], out var previous)
                && Math.Abs(previous.Max - range.Min) > 0.001)
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Warning,
                    $"Age band '{orderedBands[i]}' min should match previous band max for contiguous coverage.",
                    "universe-tables.json ageBandRangesGa"));
            }
        }

        if (ageBandRangesGa.TryGetValue("Young", out var young) && young.Min > 0.1)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Warning,
                "Young age band should start at 0.1 Ga.",
                "universe-tables.json ageBandRangesGa"));
        }

        if (ageBandRangesGa.TryGetValue("Dying", out var dying) && dying.Max < 100.0)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Warning,
                "Dying age band should reach 100 Ga.",
                "universe-tables.json ageBandRangesGa"));
        }
    }

    private static void ValidateGalaxyTables(
        GalaxyGenerationTables tables,
        List<GenerationContentValidationIssue> issues)
    {
        ValidateProceduralNameParts(
            tables.GalaxyNamePrefixes,
            tables.GalaxyNameCores,
            tables.GalaxyNameSuffixes,
            prefixPath: "galaxy-tables.json galaxyNamePrefixes",
            middlePath: "galaxy-tables.json galaxyNameCores",
            suffixPath: "galaxy-tables.json galaxyNameSuffixes",
            issues);
    }

    private static void ValidateSolarSystemTables(
        SolarSystemGenerationTables tables,
        List<GenerationContentValidationIssue> issues)
    {
        if (tables.StarCount != 1)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                "P0 requires exactly one star per system.",
                "solar-system-tables.json starCount"));
        }

        if (tables.AllowedBodyKinds.Any(kind =>
                string.Equals(kind, "GasGiant", StringComparison.OrdinalIgnoreCase)
                || string.Equals(kind, "IceGiant", StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                "P0 planet slots must be rocky only; gas-giant body kinds are not allowed.",
                "solar-system-tables.json allowedBodyKinds"));
        }

        ValidateWeightTable(tables.SystemCountWeights, "solar-system-tables.json systemCountWeights", issues);

        ValidateProceduralNameParts(
            tables.SystemNamePrefixes,
            tables.SystemNameMiddles,
            tables.SystemNameSuffixes,
            prefixPath: "solar-system-tables.json systemNamePrefixes",
            middlePath: "solar-system-tables.json systemNameMiddles",
            suffixPath: "solar-system-tables.json systemNameSuffixes",
            issues);
    }

    private static void ValidateProceduralNameParts(
        IReadOnlyList<string> prefixes,
        IReadOnlyList<string> middles,
        IReadOnlyList<string> suffixes,
        string prefixPath,
        string middlePath,
        string suffixPath,
        List<GenerationContentValidationIssue> issues)
    {
        ValidateNamePartList(prefixes, prefixPath, minLength: 1, maxLength: 16, allowDuplicates: false, issues);
        ValidateNamePartList(middles, middlePath, minLength: 1, maxLength: 16, allowDuplicates: false, issues);
        ValidateSuffixList(suffixes, suffixPath, issues);

        if (prefixes.Count == 0 || middles.Count == 0 || suffixes.Count == 0)
            return;

        var maxPrefixLength = prefixes.Max(entry => entry.Length);
        var maxMiddleLength = middles.Max(entry => entry.Length);
        var maxSuffixLength = suffixes.Where(entry => entry.Length > 0).DefaultIfEmpty(string.Empty).Max(entry => entry.Length);
        var maxNameLength = maxPrefixLength + maxMiddleLength + 1 + maxSuffixLength;
        if (maxNameLength > 64)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Longest possible name ({maxNameLength} characters) exceeds 64 character limit.",
                suffixPath));
        }
    }

    private static void ValidateNamePartList(
        IReadOnlyList<string> entries,
        string path,
        int minLength,
        int maxLength,
        bool allowDuplicates,
        List<GenerationContentValidationIssue> issues)
    {
        if (entries.Count == 0)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Name part list must be non-empty: '{path}'.",
                path));
            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (string.IsNullOrWhiteSpace(entry))
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Name part entry at index {i} must not be empty: '{path}'.",
                    path));
                continue;
            }

            if (entry.Length < minLength || entry.Length > maxLength)
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Name part '{entry}' length must be between {minLength} and {maxLength}: '{path}'.",
                    path));
            }

            if (!entry.All(char.IsLetter))
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Name part '{entry}' must contain letters only: '{path}'.",
                    path));
            }

            if (!allowDuplicates && !seen.Add(entry))
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Duplicate name part '{entry}': '{path}'.",
                    path));
            }
        }
    }

    private static void ValidateSuffixList(
        IReadOnlyList<string> suffixes,
        string path,
        List<GenerationContentValidationIssue> issues)
    {
        if (suffixes.Count == 0)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Name part list must be non-empty: '{path}'.",
                path));
            return;
        }

        var emptyCount = suffixes.Count(entry => entry.Length == 0);
        if (emptyCount != 1)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Suffix list must contain exactly one empty no-suffix entry: '{path}'.",
                path));
        }
        else if (suffixes[^1].Length != 0)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Empty no-suffix entry must be the last suffix list element: '{path}'.",
                path));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < suffixes.Count; i++)
        {
            var entry = suffixes[i];
            if (entry.Length == 0)
                continue;

            if (entry.Length > 24)
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Suffix '{entry}' length must be between 1 and 24: '{path}'.",
                    path));
            }

            if (!entry.All(char.IsLetter))
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Suffix '{entry}' must contain letters only: '{path}'.",
                    path));
            }

            if (!seen.Add(entry))
            {
                issues.Add(new GenerationContentValidationIssue(
                    GenerationContentValidationSeverity.Error,
                    $"Duplicate suffix '{entry}': '{path}'.",
                    path));
            }
        }
    }
}
