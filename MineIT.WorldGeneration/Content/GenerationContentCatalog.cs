using MineIT.WorldGeneration.Generation.Tables;

namespace MineIT.WorldGeneration.Content;

public sealed record GenerationContentLoadOptions(string ContentRootPath);

public sealed record GenerationContentLoadResult(
    GenerationContentCatalog Catalog,
    IReadOnlyList<GenerationContentValidationIssue> Issues);

public sealed record GenerationContentValidationIssue(
    GenerationContentValidationSeverity Severity,
    string Message,
    string? Path = null);

public enum GenerationContentValidationSeverity
{
    Warning,
    Error,
}

public interface IGenerationContentSource
{
    GenerationContentLoadResult Load(GenerationContentLoadOptions options);
}

public sealed class GenerationContentCatalog
{
    public required string ContentVersion { get; init; }

    public required UniverseGenerationTables Universe { get; init; }

    public required GalaxyGenerationTables Galaxy { get; init; }

    public required SolarSystemGenerationTables SolarSystem { get; init; }

    public required PlanetRollTables PlanetRolls { get; init; }

    public required PlanetTypeCentroids PlanetTypeCentroids { get; init; }

    public required ElevationGenerationTables Elevation { get; init; }

    public required SurfaceEnumMetadata SurfaceEnums { get; init; }
}

public sealed class UniverseGenerationTables
{
    public required IReadOnlyList<string> UniverseNamePrefixes { get; init; }

    public required IReadOnlyList<string> UniverseNameMiddles { get; init; }

    public required IReadOnlyList<string> UniverseNameSuffixes { get; init; }

    public required WeightTable AgeRangeWeights { get; init; }

    public required WeightTable SizeClassWeights { get; init; }

    public required IReadOnlyDictionary<string, RollRange> AgeBandRangesGa { get; init; }

    public required IReadOnlyDictionary<string, double> SizeClassVolatilityModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> AgeVolatileModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> AgeChemistryModifiers { get; init; }

    public required RollRange VolatilityBaseRange { get; init; }

    public required RollRange GalaxyCountBiasRange { get; init; }

    public required IReadOnlyDictionary<string, RollRange> GalaxyGroupCountRanges { get; init; }
}

public sealed class GalaxyGenerationTables
{
    public required IReadOnlyList<string> GalaxyNamePrefixes { get; init; }

    public required IReadOnlyList<string> GalaxyNameCores { get; init; }

    public required IReadOnlyList<string> GalaxyNameSuffixes { get; init; }

    public required WeightTable GalaxyTypeWeights { get; init; }

    public required WeightTable SectorGalaxyCountWeights { get; init; }

    public required WeightTable AgeBandWeights { get; init; }

    public required IReadOnlyDictionary<string, RollRange> TypeDiameterLightYearsRanges { get; init; }

    public required IReadOnlyDictionary<string, WeightTable> SectorGalaxyCountBySizeClass { get; init; }

    public required RollRange SectorCountRange { get; init; }

    public required RollRange HabitabilityBiasRange { get; init; }

    public double RichnessBlendFactor { get; init; } = 0.35;
}

public sealed class SolarSystemGenerationTables
{
    public required IReadOnlyList<string> SystemNamePrefixes { get; init; }

    public required IReadOnlyList<string> SystemNameMiddles { get; init; }

    public required IReadOnlyList<string> SystemNameSuffixes { get; init; }

    public int StarCount { get; init; } = 1;

    public required WeightTable SystemAgeBandWeights { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> GalaxyAgeBandSystemAgeBias { get; init; }

    public required WeightTable StarSystemTypeWeights { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> GalaxyAgeBandSystemTypeModifiers { get; init; }

    public required IReadOnlyDictionary<string, RollRange> StarSystemTypePlanetCountRanges { get; init; }

    public required WeightTable SystemCountWeights { get; init; }

    public required WeightTable ResourceBiasWeights { get; init; }

    public required IReadOnlyDictionary<string, double> ResourceBiasNormByOutcome { get; init; }

    public required IReadOnlyDictionary<string, WeightTable> PrimaryStarTypeWeightsByGalaxyAgeBand { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> UniverseAgeRangeStarModifiers { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> StarSystemTypeStarModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> StarLuminositySolarUnits { get; init; }

    public required IReadOnlyDictionary<string, double> StarSystemTypeVolatileModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> StarSystemTypeCarbonModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> StarSystemTypeSulphurModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> OrbitZoneVolatileModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> OrbitZoneCarbonModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> OrbitZoneSulphurModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> PlanetTypeHintVolatileModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> PlanetTypeHintCarbonModifiers { get; init; }

    public required IReadOnlyDictionary<string, double> PlanetTypeHintSulphurModifiers { get; init; }

    public required IReadOnlyDictionary<string, RollRange> RadiusKmRangesByPlanetTypeHint { get; init; }

    public required IReadOnlyDictionary<string, double> InnerFloorScaleBySystemType { get; init; }

    public required IReadOnlyDictionary<string, double> OuterCapScaleBySystemType { get; init; }

    public required WeightTable AsteroidBeltCountWeights { get; init; }

    public required RollRange DefaultEccentricityRange { get; init; }

    public required RollRange HighEccentricityRange { get; init; }

    public required IReadOnlyList<string> HighEccentricitySystemTypes { get; init; }

    public required RollRange RotationSpinRatioRange { get; init; }

    public required RollRange RotationHoursRange { get; init; }

    public double AsteroidBeltChance { get; init; } = 0.15;

    public double OuterOrbitCapAu { get; init; } = 50d;

    public double HabitableRichWeightBase { get; init; } = 10d;

    public IReadOnlyList<string> AllowedBodyKinds { get; init; } = ["RockyPlanet"];
}

public sealed class PlanetRollTables
{
    public IReadOnlyList<PlanetConstrainedBranchEntry> ConstrainedBranches { get; init; } = [];

    public IReadOnlyList<PlanetConstrainedRollTableEntry> ConstrainedRolls { get; init; } = [];

    public IReadOnlyList<PlanetRandomRollTableEntry> RandomRolls { get; init; } = [];
}

public sealed record PlanetConstrainedBranchEntry(
    string Property,
    string Condition,
    RollRange Range,
    string? SkewSource = null,
    double SkewScale = 0);

public sealed record PlanetConstrainedRollTableEntry(
    string Property,
    string Condition,
    WeightTable Weights);

public sealed record PlanetRandomRollTableEntry(
    string Property,
    RollRange Range);

public sealed class PlanetTypeCentroids
{
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> CentroidsByPlanetType { get; init; }
        = new Dictionary<string, IReadOnlyDictionary<string, double>>(StringComparer.OrdinalIgnoreCase);
}

public sealed class ElevationGenerationTables
{
    public required WeightTable BoundaryTypeWeights { get; init; }
}

public sealed class SurfaceEnumMetadata
{
    public IReadOnlyList<SurfaceEnumRow> Landforms { get; init; } = [];

    public IReadOnlyList<SurfaceEnumRow> Biomes { get; init; } = [];
}

public sealed record SurfaceEnumRow(string Id, string DisplayName, string? Notes = null);
