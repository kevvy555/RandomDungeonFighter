namespace MineIT.Content.Json.Dtos;

public sealed record SubstanceArchetypesFileDto
{
    public List<SubstanceArchetypeDto> Archetypes { get; init; } = [];
}

public sealed record SubstanceArchetypeDto
{
    public string Archetype { get; init; } = string.Empty;
    public ThermalRangeDto ThermalRange { get; init; } = new();
}

public sealed record ThermalRangeDto
{
    public double MinimumMeltingPointCelsius { get; init; }
    public double MaximumMeltingPointCelsius { get; init; }
    public double MinimumBoilingPointCelsius { get; init; }
    public double MaximumBoilingPointCelsius { get; init; }
    public double MinimumTransitionGapCelsius { get; init; } = 1d;
}

public sealed record SubstanceCategoriesFileDto
{
    public List<SubstanceCategoryDto> Categories { get; init; } = [];
}

public sealed record SubstanceCategoryDto
{
    public string CategoryId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Tier { get; init; } = string.Empty;
    public string Origin { get; init; } = string.Empty;
    public string DominantArchetype { get; init; } = string.Empty;
    public string Form { get; init; } = string.Empty;
    public bool CanSpawnInWorld { get; init; }
    public string ThermalBehaviour { get; init; } = string.Empty;
    public string StandardState { get; init; } = string.Empty;
    public SubstancePropertyRangesDto Properties { get; init; } = new();
}

public sealed record SubstancePropertyRangesDto
{
    public PropertyRangeDto Density { get; init; } = new();
    public PropertyRangeDto BondStrength { get; init; } = new();
    public PropertyRangeDto Reactivity { get; init; } = new();
    public PropertyRangeDto ElectricalConductivity { get; init; } = new();
    public PropertyRangeDto ThermalConductivity { get; init; } = new();
    public PropertyRangeDto? Toughness { get; init; }
    public PropertyRangeDto EnergyContent { get; init; } = new();
    public PropertyRangeDto Purity { get; init; } = new();
    public PropertyRangeDto Toxicity { get; init; } = new();
    public PropertyRangeDto Corrosiveness { get; init; } = new();
    public PropertyRangeDto NuclearStability { get; init; } = new();
    public PropertyRangeDto? Viscosity { get; init; }
}

public sealed record SubstanceGenerationFileDto
{
    public List<SubstanceGenerationProfileDto> Profiles { get; init; } = [];
}

public sealed record SubstanceGenerationProfileDto
{
    public string CategoryId { get; init; } = string.Empty;
    public string Structure { get; init; } = string.Empty;
    public List<string> ComponentArchetypes { get; init; } = [];
}

public sealed record SubstanceNamingFileDto
{
    public List<ArchetypeNamingDto> Archetypes { get; init; } = [];
}

public sealed record ArchetypeNamingDto
{
    public string Archetype { get; init; } = string.Empty;
    public List<string> Roots { get; init; } = [];
    public List<string> Textures { get; init; } = [];
    public List<string> Visuals { get; init; } = [];
}

public sealed record SubstanceScanRulesFileDto
{
    public List<SubstanceScanRuleDto> Rules { get; init; } = [];
}

public sealed record SubstanceScanRuleDto
{
    public string GeologyProfileId { get; init; } = string.Empty;
    public List<string> Archetypes { get; init; } = [];
}

public sealed record SubstanceProcessingFileDto
{
    public List<SubstanceProcessingMappingDto> Mappings { get; init; } = [];
}

public sealed record SubstanceProcessingMappingDto
{
    public string SourceCategoryId { get; init; } = string.Empty;
    public string OutputCategoryId { get; init; } = string.Empty;
}
