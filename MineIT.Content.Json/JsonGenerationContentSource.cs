using System.Text.Json;
using MineIT.Content.Json.Dtos;
using MineIT.Content.Json.Mapping;
using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Generation.Tables;

namespace MineIT.Content.Json;

public sealed class JsonGenerationContentSource : IGenerationContentSource
{
    public GenerationContentLoadResult Load(GenerationContentLoadOptions options)
    {
        var issues = new List<GenerationContentValidationIssue>();
        var root = options.ContentRootPath;

        if (!Directory.Exists(root))
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Generation content root path does not exist: '{root}'."));
            return new GenerationContentLoadResult(CreateFallbackCatalog("0.0.0"), issues);
        }

        var manifestPath = Path.Combine(root, "generation-manifest.json");
        if (!File.Exists(manifestPath))
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Missing generation manifest: '{manifestPath}'."));
            return new GenerationContentLoadResult(CreateFallbackCatalog("0.0.0"), issues);
        }

        var jsonOptions = ContentJsonSerializerOptions.Create();
        GenerationContentManifestDto manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<GenerationContentManifestDto>(
                File.ReadAllText(manifestPath),
                jsonOptions) ?? new GenerationContentManifestDto();
        }
        catch (Exception ex)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Failed to parse generation manifest: {ex.Message}",
                manifestPath));
            return new GenerationContentLoadResult(CreateFallbackCatalog("0.0.0"), issues);
        }

        var aggregated = new GenerationContentMapper.AggregatedGenerationContentDto
        {
            ContentVersion = manifest.ContentVersion,
            Universe = ReadSection<GenerationUniverseTablesFileDto>(root, "universe-tables.json", jsonOptions, issues)
                ?? new GenerationUniverseTablesFileDto(),
            Galaxy = ReadSection<GenerationGalaxyTablesFileDto>(root, "galaxy-tables.json", jsonOptions, issues)
                ?? new GenerationGalaxyTablesFileDto(),
            SolarSystem = ReadSection<GenerationSolarSystemTablesFileDto>(root, "solar-system-tables.json", jsonOptions, issues)
                ?? new GenerationSolarSystemTablesFileDto(),
            PlanetRolls = ReadSection<GenerationPlanetRollTablesFileDto>(root, "planet-roll-tables.json", jsonOptions, issues)
                ?? new GenerationPlanetRollTablesFileDto(),
            PlanetTypeCentroids = ReadSection<GenerationPlanetTypeCentroidsFileDto>(root, "planet-type-centroids.json", jsonOptions, issues)
                ?? new GenerationPlanetTypeCentroidsFileDto(),
            Elevation = ReadSection<GenerationElevationTablesFileDto>(root, "elevation-tables.json", jsonOptions, issues)
                ?? new GenerationElevationTablesFileDto(),
            SurfaceEnums = ReadSection<GenerationSurfaceEnumsFileDto>(root, "surface-enums.json", jsonOptions, issues)
                ?? new GenerationSurfaceEnumsFileDto(),
        };

        var catalog = GenerationContentMapper.Map(aggregated, issues);
        issues.AddRange(GenerationContentValidator.Validate(catalog));
        return new GenerationContentLoadResult(catalog, issues);
    }

    private static GenerationContentCatalog CreateFallbackCatalog(string contentVersion) =>
        new()
        {
            ContentVersion = contentVersion,
            Universe = new UniverseGenerationTables
            {
                UniverseNamePrefixes = ["Astra", "Omni"],
                UniverseNameMiddles = ["ion", "ara"],
                UniverseNameSuffixes = ["Continuum", "Creation", ""],
                AgeRangeWeights = new WeightTable(new Dictionary<string, int> { ["Mature"] = 1 }),
                SizeClassWeights = new WeightTable(new Dictionary<string, int> { ["Medium"] = 1 }),
                AgeBandRangesGa = new Dictionary<string, RollRange>(),
                SizeClassVolatilityModifiers = new Dictionary<string, double>(),
                AgeVolatileModifiers = new Dictionary<string, double>(),
                AgeChemistryModifiers = new Dictionary<string, double>(),
                VolatilityBaseRange = new RollRange(0, 1),
                GalaxyCountBiasRange = new RollRange(0, 1),
                GalaxyGroupCountRanges = new Dictionary<string, RollRange>
                {
                    ["Medium"] = new RollRange(5, 20),
                },
            },
            Galaxy = new GalaxyGenerationTables
            {
                GalaxyNamePrefixes = ["Vor", "Kel"],
                GalaxyNameCores = ["ara", "ion"],
                GalaxyNameSuffixes = ["Spiral", "Reach", ""],
                GalaxyTypeWeights = new WeightTable(new Dictionary<string, int> { ["Spiral"] = 1 }),
                SectorGalaxyCountWeights = new WeightTable(new Dictionary<string, int> { ["1"] = 1 }),
                AgeBandWeights = new WeightTable(new Dictionary<string, int> { ["Mature"] = 1 }),
                TypeDiameterLightYearsRanges = new Dictionary<string, RollRange>
                {
                    ["Spiral"] = new RollRange(10000, 120000),
                },
                SectorGalaxyCountBySizeClass = new Dictionary<string, WeightTable>
                {
                    ["Medium"] = new WeightTable(new Dictionary<string, int> { ["1"] = 1 }),
                },
                SectorCountRange = new RollRange(10, 10000),
                HabitabilityBiasRange = new RollRange(0.25, 0.85),
            },
            SolarSystem = GenerationContentFallbacks.CreateMinimalSolarSystemTables(),
            PlanetRolls = new PlanetRollTables(),
            PlanetTypeCentroids = new PlanetTypeCentroids(),
            Elevation = new ElevationGenerationTables
            {
                BoundaryTypeWeights = new WeightTable(new Dictionary<string, int> { ["Convergent"] = 1 }),
            },
            SurfaceEnums = new SurfaceEnumMetadata(),
        };

    private static T? ReadSection<T>(
        string root,
        string fileName,
        JsonSerializerOptions jsonOptions,
        List<GenerationContentValidationIssue> issues)
        where T : class
    {
        var path = Path.Combine(root, fileName);
        if (!File.Exists(path))
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Generation content file missing: '{fileName}'.",
                fileName));
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), jsonOptions);
        }
        catch (Exception ex)
        {
            issues.Add(new GenerationContentValidationIssue(
                GenerationContentValidationSeverity.Error,
                $"Failed to parse '{fileName}': {ex.Message}",
                fileName));
            return null;
        }
    }
}
