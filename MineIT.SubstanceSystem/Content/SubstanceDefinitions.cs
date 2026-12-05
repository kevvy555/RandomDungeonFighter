using MineIT.SubstanceSystem.Model;

namespace MineIT.SubstanceSystem.Content;

public sealed record SubstancePropertyRanges
{
    public required PropertyRange Density { get; init; }
    public required PropertyRange BondStrength { get; init; }
    public required PropertyRange Reactivity { get; init; }
    public required PropertyRange ElectricalConductivity { get; init; }
    public required PropertyRange ThermalConductivity { get; init; }
    public PropertyRange? Toughness { get; init; }
    public required PropertyRange EnergyContent { get; init; }
    public required PropertyRange Purity { get; init; }
    public required PropertyRange Toxicity { get; init; }
    public required PropertyRange Corrosiveness { get; init; }
    public required PropertyRange NuclearStability { get; init; }
    public PropertyRange? Viscosity { get; init; }
}

public sealed record ThermalRangeDefinition
{
    public required double MinimumMeltingPointCelsius { get; init; }
    public required double MaximumMeltingPointCelsius { get; init; }
    public required double MinimumBoilingPointCelsius { get; init; }
    public required double MaximumBoilingPointCelsius { get; init; }
    public double MinimumTransitionGapCelsius { get; init; } = 1d;
}

public sealed record SubstanceCategoryDefinition
{
    public required SubstanceCategoryId CategoryId { get; init; }
    public required string Name { get; init; }
    public ProgressionTier Tier { get; init; }
    public SubstanceOrigin Origin { get; init; }
    public ElementArchetype DominantArchetype { get; init; }
    public required string Form { get; init; }
    public bool CanSpawnInWorld { get; init; }
    public ThermalBehaviour ThermalBehaviour { get; init; }
    public StandardState StandardState { get; init; }
    public required SubstancePropertyRanges PropertyRanges { get; init; }
    public ThermalRangeDefinition? ThermalRange { get; init; }
}

public sealed record SubstanceGenerationProfileDefinition
{
    public required SubstanceCategoryId CategoryId { get; init; }
    public CompositionStructure Structure { get; init; }
    public required IReadOnlyList<ElementArchetype> ComponentArchetypes { get; init; }
}

public sealed record ArchetypeNamingDefinition
{
    public required ElementArchetype Archetype { get; init; }
    public required IReadOnlyList<string> Roots { get; init; }
    public required IReadOnlyList<string> Textures { get; init; }
    public required IReadOnlyList<string> Visuals { get; init; }
}

public sealed record SubstanceProcessingMapping
{
    public required SubstanceCategoryId SourceCategoryId { get; init; }
    public required SubstanceCategoryId OutputCategoryId { get; init; }
}

public sealed class SubstanceCatalog
{
    public required string ContentVersion { get; init; }
    public IReadOnlyDictionary<SubstanceCategoryId, SubstanceCategoryDefinition> Categories { get; init; }
        = new Dictionary<SubstanceCategoryId, SubstanceCategoryDefinition>();
    public IReadOnlyDictionary<SubstanceCategoryId, SubstanceGenerationProfileDefinition> GenerationProfiles { get; init; }
        = new Dictionary<SubstanceCategoryId, SubstanceGenerationProfileDefinition>();
    public IReadOnlyDictionary<ElementArchetype, ArchetypeNamingDefinition> Naming { get; init; }
        = new Dictionary<ElementArchetype, ArchetypeNamingDefinition>();
    public IReadOnlyDictionary<string, IReadOnlyList<ElementArchetype>> ScanRules { get; init; }
        = new Dictionary<string, IReadOnlyList<ElementArchetype>>(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<SubstanceCategoryId, SubstanceProcessingMapping> ProcessingMappings { get; init; }
        = new Dictionary<SubstanceCategoryId, SubstanceProcessingMapping>();
}

public enum SubstanceContentIssueSeverity
{
    Warning,
    Error,
}

public sealed record SubstanceContentIssue(
    SubstanceContentIssueSeverity Severity,
    string Message,
    string? Path = null);

public sealed record SubstanceContentLoadOptions(string ContentRootPath);

public sealed record SubstanceContentLoadResult(
    SubstanceCatalog Catalog,
    IReadOnlyList<SubstanceContentIssue> Issues);

public interface ISubstanceDefinitionSource
{
    SubstanceContentLoadResult Load(SubstanceContentLoadOptions options);
}
