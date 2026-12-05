using MineIT.SubstanceSystem.Model;
using MineIT.SubstanceSystem.State;

namespace MineIT.SubstanceSystem.Contracts;

public sealed record ScanSubstancesRequest(
    SectorKey SectorKey,
    ulong WorldSeed,
    string GeologyProfileId,
    int WorldGenerationVersion,
    long CompletedAtTick);

public sealed record SurveySubstanceRequest(
    SectorKey SectorKey,
    FeatureKey FeatureKey,
    string FeatureForm,
    ProgressionTier MaximumTier,
    long SurveyedAtTick)
{
    // A canonical geological occurrence may supply its already determined raw category.
    // Ordinary feature surveys retain the existing category-selection rules.
    public SubstanceCategoryId? RequiredCategoryId { get; init; }
    // A homogeneous field's canonical geology may differ from an earlier scan of
    // another point in its sector. A scan is still required before actual discovery.
    public string? CanonicalGeologyProfileId { get; init; }
}

public sealed record AnalyzeSubstanceRequest(
    SubstanceId SubstanceId,
    bool SampleIsAvailableAtAnalyzer,
    long AnalyzedAtTick);

public sealed record ProcessSubstanceRequest(
    SubstanceId SourceSubstanceId,
    long ProcessedAtTick);

/// <summary>
/// Creates an analyzed substance identity for a category using the normal generation/naming pipeline
/// (used for starter cargo and other bootstrap cases that are not surveyed from terrain).
/// </summary>
public sealed record BootstrapAnalyzedSubstanceRequest(
    SubstanceCategoryId CategoryId,
    FeatureKey FeatureKey,
    SectorKey SectorKey,
    ulong WorldSeed,
    long CreatedAtTick);

public sealed record SubstanceQuery(
    SubstanceId SubstanceId,
    double AmbientTemperatureCelsius = 20d);

public abstract record SubstanceSnapshot(
    SubstanceId SubstanceId,
    string Name,
    DiscoveryStage DiscoveryStage);

public sealed record SurveyedSubstanceSnapshot(
    SubstanceId SubstanceId,
    string Name,
    ElementArchetype DominantArchetype,
    string Form,
    double Density)
    : SubstanceSnapshot(SubstanceId, Name, DiscoveryStage.Surveyed);

public sealed record AnalyzedSubstanceSnapshot(
    SubstanceId SubstanceId,
    SubstanceCategoryId CategoryId,
    string Name,
    ElementArchetype DominantArchetype,
    string Form,
    SubstanceType SubstanceType,
    SubstanceState State,
    ThermalBehaviour ThermalBehaviour,
    double? MeltingPointCelsius,
    double? BoilingPointCelsius,
    IReadOnlyList<SubstanceComponent> Composition,
    SubstancePropertySet Properties,
    bool IsFuel,
    bool IsRefined,
    double? InsulationRating,
    double RefiningDifficulty)
    : SubstanceSnapshot(SubstanceId, Name, DiscoveryStage.Analyzed);

public sealed record ScanSubstancesResult(
    bool IsAccepted,
    string Code,
    string Message,
    SubstanceScanRecord? Scan = null);

public sealed record SurveySubstanceResult(
    bool IsAccepted,
    string Code,
    string Message,
    SurveyedSubstanceSnapshot? Substance = null);

public sealed record AnalyzeSubstanceResult(
    bool IsAccepted,
    string Code,
    string Message,
    AnalyzedSubstanceSnapshot? Substance = null);

public sealed record ProcessSubstanceResult(
    bool IsAccepted,
    string Code,
    string Message,
    AnalyzedSubstanceSnapshot? Substance = null);

public sealed record BootstrapAnalyzedSubstanceResult(
    bool IsAccepted,
    string Code,
    string Message,
    AnalyzedSubstanceSnapshot? Substance = null);

public sealed record SubstanceQueryResult(
    bool IsFound,
    string Code,
    SubstanceSnapshot? Substance = null);
