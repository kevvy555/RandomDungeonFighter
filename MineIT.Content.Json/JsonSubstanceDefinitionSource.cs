using System.Text.Json;
using MineIT.Content.Json.Dtos;
using MineIT.SubstanceSystem.Content;
using MineIT.SubstanceSystem.Model;

namespace MineIT.Content.Json;

public sealed class JsonSubstanceDefinitionSource : ISubstanceDefinitionSource
{
    private const string SupportedContentMajor = "3.";

    public SubstanceContentLoadResult Load(SubstanceContentLoadOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var issues = new List<SubstanceContentIssue>();
        var root = options.ContentRootPath;
        var empty = new SubstanceCatalog { ContentVersion = "0.0.0" };

        if (!Directory.Exists(root))
            return Error(empty, issues, $"Content root path does not exist: '{root}'.", root);

        var jsonOptions = ContentJsonSerializerOptions.Create();
        var manifest = ReadRequired<ContentManifestDto>(root, "content-manifest.json", jsonOptions, issues);
        if (manifest is null)
            return new SubstanceContentLoadResult(empty, issues);
        if (!manifest.ContentVersion.StartsWith(SupportedContentMajor, StringComparison.Ordinal))
        {
            issues.Add(new SubstanceContentIssue(
                SubstanceContentIssueSeverity.Error,
                $"Unsupported substance content version '{manifest.ContentVersion}'. Expected major version 3.",
                "content-manifest.json"));
        }

        var archetypes = ReadRequired<SubstanceArchetypesFileDto>(root, "substance-archetypes.json", jsonOptions, issues);
        var categories = ReadRequired<SubstanceCategoriesFileDto>(root, "substance-categories.json", jsonOptions, issues);
        var generation = ReadRequired<SubstanceGenerationFileDto>(root, "substance-generation.json", jsonOptions, issues);
        var naming = ReadRequired<SubstanceNamingFileDto>(root, "substance-naming.json", jsonOptions, issues);
        var scanRules = ReadRequired<SubstanceScanRulesFileDto>(root, "substance-scan-rules.json", jsonOptions, issues);
        var processing = ReadRequired<SubstanceProcessingFileDto>(root, "substance-processing.json", jsonOptions, issues);
        if (archetypes is null || categories is null || generation is null || naming is null || scanRules is null || processing is null)
            return new SubstanceContentLoadResult(new SubstanceCatalog { ContentVersion = manifest.ContentVersion }, issues);

        var catalog = Map(manifest.ContentVersion, archetypes, categories, generation, naming, scanRules, processing, issues);
        issues.AddRange(SubstanceCatalogValidator.Validate(catalog));
        return new SubstanceContentLoadResult(catalog, issues);
    }

    private static SubstanceCatalog Map(
        string contentVersion,
        SubstanceArchetypesFileDto archetypesDto,
        SubstanceCategoriesFileDto categoriesDto,
        SubstanceGenerationFileDto generationDto,
        SubstanceNamingFileDto namingDto,
        SubstanceScanRulesFileDto scanRulesDto,
        SubstanceProcessingFileDto processingDto,
        ICollection<SubstanceContentIssue> issues)
    {
        var thermalByArchetype = new Dictionary<ElementArchetype, ThermalRangeDefinition>();
        foreach (var dto in archetypesDto.Archetypes)
        {
            if (!TryParse(dto.Archetype, "archetype", "substance-archetypes.json", issues, out ElementArchetype archetype))
                continue;
            if (!thermalByArchetype.TryAdd(archetype, Map(dto.ThermalRange)))
                Duplicate(issues, dto.Archetype, "archetype", "substance-archetypes.json");
        }

        var categories = new Dictionary<SubstanceCategoryId, SubstanceCategoryDefinition>();
        foreach (var dto in categoriesDto.Categories)
        {
            var path = $"substance-categories.json:{dto.CategoryId}";
            if (!TryParse(dto.Tier, "tier", path, issues, out ProgressionTier tier)
                || !TryParse(dto.Origin, "origin", path, issues, out SubstanceOrigin origin)
                || !TryParse(dto.DominantArchetype, "archetype", path, issues, out ElementArchetype archetype)
                || !TryParse(dto.ThermalBehaviour, "thermal behaviour", path, issues, out ThermalBehaviour thermal)
                || !TryParse(dto.StandardState, "standard state", path, issues, out StandardState standardState))
            {
                continue;
            }

            try
            {
                var id = new SubstanceCategoryId(dto.CategoryId);
                var category = new SubstanceCategoryDefinition
                {
                    CategoryId = id,
                    Name = dto.Name,
                    Tier = tier,
                    Origin = origin,
                    DominantArchetype = archetype,
                    Form = dto.Form,
                    CanSpawnInWorld = dto.CanSpawnInWorld,
                    ThermalBehaviour = thermal,
                    StandardState = standardState,
                    PropertyRanges = Map(dto.Properties),
                    ThermalRange = thermal == ThermalBehaviour.ChangesState
                        && thermalByArchetype.TryGetValue(archetype, out var range)
                            ? range
                            : null,
                };
                if (!categories.TryAdd(id, category))
                    Duplicate(issues, dto.CategoryId, "category", path);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                issues.Add(new SubstanceContentIssue(SubstanceContentIssueSeverity.Error, ex.Message, path));
            }
        }

        var profiles = new Dictionary<SubstanceCategoryId, SubstanceGenerationProfileDefinition>();
        foreach (var dto in generationDto.Profiles)
        {
            var path = $"substance-generation.json:{dto.CategoryId}";
            if (!TryParse(dto.Structure, "composition structure", path, issues, out CompositionStructure structure))
                continue;
            var componentArchetypes = new List<ElementArchetype>();
            foreach (var value in dto.ComponentArchetypes)
            {
                if (TryParse(value, "component archetype", path, issues, out ElementArchetype parsed))
                    componentArchetypes.Add(parsed);
            }

            var id = new SubstanceCategoryId(dto.CategoryId);
            if (!profiles.TryAdd(id, new SubstanceGenerationProfileDefinition
                {
                    CategoryId = id,
                    Structure = structure,
                    ComponentArchetypes = componentArchetypes,
                }))
            {
                Duplicate(issues, dto.CategoryId, "generation profile", path);
            }
        }

        var naming = new Dictionary<ElementArchetype, ArchetypeNamingDefinition>();
        foreach (var dto in namingDto.Archetypes)
        {
            if (!TryParse(dto.Archetype, "naming archetype", "substance-naming.json", issues, out ElementArchetype archetype))
                continue;
            if (!naming.TryAdd(archetype, new ArchetypeNamingDefinition
                {
                    Archetype = archetype,
                    Roots = dto.Roots,
                    Textures = dto.Textures,
                    Visuals = dto.Visuals,
                }))
            {
                Duplicate(issues, dto.Archetype, "naming archetype", "substance-naming.json");
            }
        }

        var scanRules = new Dictionary<string, IReadOnlyList<ElementArchetype>>(StringComparer.OrdinalIgnoreCase);
        foreach (var dto in scanRulesDto.Rules)
        {
            var parsed = new List<ElementArchetype>();
            foreach (var value in dto.Archetypes)
            {
                if (TryParse(value, "scan archetype", dto.GeologyProfileId, issues, out ElementArchetype archetype))
                    parsed.Add(archetype);
            }
            if (!scanRules.TryAdd(dto.GeologyProfileId, parsed))
                Duplicate(issues, dto.GeologyProfileId, "scan rule", "substance-scan-rules.json");
        }

        var processing = new Dictionary<SubstanceCategoryId, SubstanceProcessingMapping>();
        foreach (var dto in processingDto.Mappings)
        {
            var source = new SubstanceCategoryId(dto.SourceCategoryId);
            var output = new SubstanceCategoryId(dto.OutputCategoryId);
            if (!processing.TryAdd(source, new SubstanceProcessingMapping
                {
                    SourceCategoryId = source,
                    OutputCategoryId = output,
                }))
            {
                Duplicate(issues, dto.SourceCategoryId, "processing mapping", "substance-processing.json");
            }
        }

        return new SubstanceCatalog
        {
            ContentVersion = contentVersion,
            Categories = categories,
            GenerationProfiles = profiles,
            Naming = naming,
            ScanRules = scanRules,
            ProcessingMappings = processing,
        };
    }

    private static SubstancePropertyRanges Map(SubstancePropertyRangesDto dto) => new()
    {
        Density = Map(dto.Density),
        BondStrength = Map(dto.BondStrength),
        Reactivity = Map(dto.Reactivity),
        ElectricalConductivity = Map(dto.ElectricalConductivity),
        ThermalConductivity = Map(dto.ThermalConductivity),
        Toughness = dto.Toughness is null ? null : Map(dto.Toughness),
        EnergyContent = Map(dto.EnergyContent),
        Purity = Map(dto.Purity),
        Toxicity = Map(dto.Toxicity),
        Corrosiveness = Map(dto.Corrosiveness),
        NuclearStability = Map(dto.NuclearStability),
        Viscosity = dto.Viscosity is null ? null : Map(dto.Viscosity),
    };

    private static PropertyRange Map(PropertyRangeDto dto) => new(dto.Min, dto.Max);

    private static ThermalRangeDefinition Map(ThermalRangeDto dto) => new()
    {
        MinimumMeltingPointCelsius = dto.MinimumMeltingPointCelsius,
        MaximumMeltingPointCelsius = dto.MaximumMeltingPointCelsius,
        MinimumBoilingPointCelsius = dto.MinimumBoilingPointCelsius,
        MaximumBoilingPointCelsius = dto.MaximumBoilingPointCelsius,
        MinimumTransitionGapCelsius = dto.MinimumTransitionGapCelsius,
    };

    private static T? ReadRequired<T>(
        string root,
        string fileName,
        JsonSerializerOptions options,
        ICollection<SubstanceContentIssue> issues)
        where T : class
    {
        var path = Path.Combine(root, fileName);
        if (!File.Exists(path))
        {
            issues.Add(new SubstanceContentIssue(SubstanceContentIssueSeverity.Error, $"Missing required content file '{fileName}'.", fileName));
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), options);
        }
        catch (Exception ex)
        {
            issues.Add(new SubstanceContentIssue(SubstanceContentIssueSeverity.Error, $"Failed to parse '{fileName}': {ex.Message}", fileName));
            return null;
        }
    }

    private static bool TryParse<T>(
        string value,
        string field,
        string path,
        ICollection<SubstanceContentIssue> issues,
        out T parsed)
        where T : struct, Enum
    {
        if (Enum.TryParse(value, ignoreCase: true, out parsed))
            return true;
        issues.Add(new SubstanceContentIssue(SubstanceContentIssueSeverity.Error, $"Unknown {field} '{value}'.", path));
        return false;
    }

    private static void Duplicate(
        ICollection<SubstanceContentIssue> issues,
        string id,
        string kind,
        string path) =>
        issues.Add(new SubstanceContentIssue(SubstanceContentIssueSeverity.Error, $"Duplicate {kind} '{id}'.", path));

    private static SubstanceContentLoadResult Error(
        SubstanceCatalog catalog,
        ICollection<SubstanceContentIssue> issues,
        string message,
        string path)
    {
        issues.Add(new SubstanceContentIssue(SubstanceContentIssueSeverity.Error, message, path));
        return new SubstanceContentLoadResult(catalog, issues.ToArray());
    }
}
