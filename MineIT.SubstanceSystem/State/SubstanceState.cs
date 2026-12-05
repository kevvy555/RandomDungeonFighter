using MineIT.SubstanceSystem.Model;

namespace MineIT.SubstanceSystem.State;

public sealed record SubstanceComponent(
    string ComponentId,
    string NameRoot,
    ElementArchetype Archetype,
    double Fraction);

public sealed record SubstancePropertySet(
    double Density,
    double BondStrength,
    double Reactivity,
    double ElectricalConductivity,
    double ThermalConductivity,
    double? Toughness,
    double EnergyContent,
    double Purity,
    double Toxicity,
    double Corrosiveness,
    double NuclearStability,
    double? Viscosity);

public sealed record SubstanceScanRecord(
    SectorKey SectorKey,
    ulong WorldSeed,
    string GeologyProfileId,
    int WorldGenerationVersion,
    IReadOnlyList<ElementArchetype> DetectedArchetypes,
    long CompletedAtTick);

public sealed record SurveyedSubstance(
    SubstanceId SubstanceId,
    SubstanceCategoryId CategoryId,
    SectorKey SectorKey,
    FeatureKey FeatureKey,
    ElementArchetype DominantArchetype,
    string Form,
    double Density,
    string PreAnalysisName,
    GenerationKey GenerationKey,
    int SubstanceGenerationVersion,
    long SurveyedAtTick);

public sealed record AnalyzedSubstance(
    SubstanceId SubstanceId,
    SubstanceCategoryId CategoryId,
    SectorKey SectorKey,
    FeatureKey FeatureKey,
    ElementArchetype DominantArchetype,
    string Form,
    string Name,
    SubstanceType SubstanceType,
    ThermalBehaviour ThermalBehaviour,
    StandardState StandardState,
    double? MeltingPointCelsius,
    double? BoilingPointCelsius,
    IReadOnlyList<SubstanceComponent> Composition,
    SubstancePropertySet Properties,
    GenerationKey GenerationKey,
    int SubstanceGenerationVersion,
    long SurveyedAtTick,
    long AnalyzedAtTick);

public sealed class SubstanceLedger
{
    private readonly Dictionary<SectorKey, SubstanceScanRecord> _scans = [];
    private readonly Dictionary<FeatureKey, SurveyedSubstance> _surveyedByFeature = [];
    private readonly Dictionary<SubstanceId, SurveyedSubstance> _surveyedById = [];
    private readonly Dictionary<FeatureKey, AnalyzedSubstance> _analyzedByFeature = [];
    private readonly Dictionary<SubstanceId, AnalyzedSubstance> _analyzedById = [];

    public IReadOnlyCollection<SubstanceScanRecord> Scans => _scans.Values;
    public IReadOnlyCollection<SurveyedSubstance> SurveyedSubstances => _surveyedById.Values;
    public IReadOnlyCollection<AnalyzedSubstance> AnalyzedSubstances => _analyzedById.Values;

    public bool TryGetScan(SectorKey key, out SubstanceScanRecord? scan) => _scans.TryGetValue(key, out scan);
    public bool TryGetSurveyed(SubstanceId id, out SurveyedSubstance? substance) => _surveyedById.TryGetValue(id, out substance);
    public bool TryGetAnalyzed(SubstanceId id, out AnalyzedSubstance? substance) => _analyzedById.TryGetValue(id, out substance);
    public bool TryGetSurveyed(FeatureKey key, out SurveyedSubstance? substance) => _surveyedByFeature.TryGetValue(key, out substance);
    public bool TryGetAnalyzed(FeatureKey key, out AnalyzedSubstance? substance) => _analyzedByFeature.TryGetValue(key, out substance);

    public void RecordScan(SubstanceScanRecord scan) => _scans[scan.SectorKey] = scan;

    public void RecordSurveyed(SurveyedSubstance substance)
    {
        if (_analyzedByFeature.ContainsKey(substance.FeatureKey))
            throw new InvalidOperationException($"Feature '{substance.FeatureKey}' is already analyzed.");

        _surveyedByFeature[substance.FeatureKey] = substance;
        _surveyedById[substance.SubstanceId] = substance;
    }

    public void RecordAnalyzed(AnalyzedSubstance substance)
    {
        _surveyedByFeature.Remove(substance.FeatureKey);
        _surveyedById.Remove(substance.SubstanceId);
        _analyzedByFeature[substance.FeatureKey] = substance;
        _analyzedById[substance.SubstanceId] = substance;
    }

    public void Clear()
    {
        _scans.Clear();
        _surveyedByFeature.Clear();
        _surveyedById.Clear();
        _analyzedByFeature.Clear();
        _analyzedById.Clear();
    }
}
