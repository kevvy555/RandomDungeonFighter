using System.Globalization;
using MineIT.SubstanceSystem.Content;
using MineIT.SubstanceSystem.Contracts;
using MineIT.SubstanceSystem.Generation;
using MineIT.SubstanceSystem.Model;
using MineIT.SubstanceSystem.State;

namespace MineIT.SubstanceSystem;

public sealed class UniformSubstanceCandidateSelector : ISubstanceCandidateSelector
{
    public SubstanceCategoryDefinition Select(
        IReadOnlyList<SubstanceCategoryDefinition> candidates,
        ulong deterministicSeed)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        if (candidates.Count == 0)
            throw new ArgumentException("At least one candidate is required.", nameof(candidates));

        return candidates[new DeterministicRandom(deterministicSeed).NextInt32(candidates.Count)];
    }
}

public sealed class SubstanceSystem : ISubstanceSystem
{
    public const double StandardAmbientTemperatureCelsius = 20d;

    private readonly ISubstanceCandidateSelector _candidateSelector;
    private readonly double _fuelThreshold;
    private readonly double _refinementThreshold;
    private readonly double _plasmaThresholdCelsius;

    public SubstanceSystem(
        SubstanceCatalog catalog,
        ISubstanceCandidateSelector? candidateSelector = null,
        double fuelThreshold = 0.3d,
        double refinementThreshold = 0.9d,
        double plasmaThresholdCelsius = 10_000d)
    {
        Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _candidateSelector = candidateSelector ?? new UniformSubstanceCandidateSelector();
        _fuelThreshold = ValidateThreshold(fuelThreshold, nameof(fuelThreshold));
        _refinementThreshold = ValidateThreshold(refinementThreshold, nameof(refinementThreshold));
        if (!double.IsFinite(plasmaThresholdCelsius))
            throw new ArgumentOutOfRangeException(nameof(plasmaThresholdCelsius));
        _plasmaThresholdCelsius = plasmaThresholdCelsius;
    }

    public SubstanceCatalog Catalog { get; }

    public ScanSubstancesResult Scan(SubstanceLedger ledger, ScanSubstancesRequest request)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(request);

        if (ledger.TryGetScan(request.SectorKey, out var existing) && existing is not null)
            return new ScanSubstancesResult(true, "already-scanned", "The sector has already been scanned.", existing);

        if (!Catalog.ScanRules.TryGetValue(request.GeologyProfileId, out var configured))
        {
            return new ScanSubstancesResult(
                false,
                "unknown-geology-profile",
                $"No substance scan rule exists for geology profile '{request.GeologyProfileId}'.");
        }

        var archetypes = configured.Distinct().Order().ToArray();
        if (archetypes.Length == 0)
            return new ScanSubstancesResult(false, "empty-scan-rule", "The geology scan rule contains no archetypes.");

        var scan = new SubstanceScanRecord(
            request.SectorKey,
            request.WorldSeed,
            request.GeologyProfileId,
            request.WorldGenerationVersion,
            archetypes,
            request.CompletedAtTick);
        ledger.RecordScan(scan);
        return new ScanSubstancesResult(true, "scanned", "Substance archetypes detected.", scan);
    }

    public SurveySubstanceResult Survey(SubstanceLedger ledger, SurveySubstanceRequest request)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(request);

        if (ledger.TryGetAnalyzed(request.FeatureKey, out var analyzed) && analyzed is not null)
            return AcceptedSurvey(ToSurveyedSnapshot(analyzed), "already-analyzed");
        if (ledger.TryGetSurveyed(request.FeatureKey, out var surveyed) && surveyed is not null)
            return AcceptedSurvey(ToSnapshot(surveyed), "already-surveyed");

        if (!ledger.TryGetScan(request.SectorKey, out var scan) || scan is null)
            return RejectedSurvey("scan-required", "The feature's sector must be scanned before surveying.");

        var archetypes = scan.DetectedArchetypes;
        if (request.CanonicalGeologyProfileId is { } canonicalGeology)
        {
            if (!Catalog.ScanRules.TryGetValue(canonicalGeology, out var canonicalArchetypes))
                return RejectedSurvey("unknown-geology-profile", $"No substance scan rule exists for '{canonicalGeology}'.");
            archetypes = canonicalArchetypes.Distinct().Order().ToArray();
        }

        var candidates = Catalog.Categories.Values
            .Where(category => category.CanSpawnInWorld
                && category.Origin == SubstanceOrigin.Raw
                && category.Tier <= request.MaximumTier
                && archetypes.Contains(category.DominantArchetype)
                && (request.CanonicalGeologyProfileId is null ||
                    (category.StandardState == StandardState.Solid && category.DominantArchetype != ElementArchetype.Organic))
                && (request.RequiredCategoryId is null || category.CategoryId == request.RequiredCategoryId.Value))
            .OrderBy(category => category.CategoryId.Value, StringComparer.Ordinal)
            .ToArray();

        var formMatches = candidates
            .Where(category =>
                category.Form.Contains(request.FeatureForm, StringComparison.OrdinalIgnoreCase)
                || category.Name.Contains(request.FeatureForm, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        // Geological rock fields may contain any eligible solid geological category.
        // Preserve the existing form preference for other survey features.
        if (request.CanonicalGeologyProfileId is null && formMatches.Length > 0)
            candidates = formMatches;
        if (candidates.Length == 0)
            return RejectedSurvey("no-eligible-category", "No raw substance category is eligible for this feature.");

        var selectionKey = StableIdentity.CreateGenerationKey(
            StableIdentity.UInt64(scan.WorldSeed),
            request.SectorKey.ToString(),
            request.FeatureKey.Value,
            scan.WorldGenerationVersion.ToString(CultureInfo.InvariantCulture),
            SubstanceGenerationVersion.Current.ToString(CultureInfo.InvariantCulture),
            Catalog.ContentVersion);
        var category = _candidateSelector.Select(candidates, StableIdentity.DeriveSeed(selectionKey, "category"));
        var generationKey = StableIdentity.CreateGenerationKey(selectionKey.Value, category.CategoryId.Value);
        var densityRandom = Random(generationKey, "survey-density");
        var density = Roll(category.PropertyRanges.Density, densityRandom);
        var substanceId = StableIdentity.CreateSubstanceId(generationKey);
        var name = CreatePreAnalysisName(category, density, Random(generationKey, "survey-naming"));

        var created = new SurveyedSubstance(
            substanceId,
            category.CategoryId,
            request.SectorKey,
            request.FeatureKey,
            category.DominantArchetype,
            category.Form,
            density,
            name,
            generationKey,
            SubstanceGenerationVersion.Current,
            request.SurveyedAtTick);
        ledger.RecordSurveyed(created);
        return AcceptedSurvey(ToSnapshot(created), "surveyed");
    }

    public AnalyzeSubstanceResult Analyze(SubstanceLedger ledger, AnalyzeSubstanceRequest request)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(request);

        if (ledger.TryGetAnalyzed(request.SubstanceId, out var existing) && existing is not null)
            return AcceptedAnalysis(ToSnapshot(existing), "already-analyzed");
        if (!ledger.TryGetSurveyed(request.SubstanceId, out var surveyed) || surveyed is null)
            return RejectedAnalysis("unknown-surveyed-substance", "The surveyed substance was not found.");
        if (!request.SampleIsAvailableAtAnalyzer)
            return RejectedAnalysis("sample-required", "The surveyed sample must be available at the analyzer.");

        var analyzed = CompleteAnalysis(surveyed, request.AnalyzedAtTick);
        ledger.RecordAnalyzed(analyzed);
        return AcceptedAnalysis(ToSnapshot(analyzed), "analyzed");
    }

    public ProcessSubstanceResult Process(SubstanceLedger ledger, ProcessSubstanceRequest request)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(request);

        if (!ledger.TryGetAnalyzed(request.SourceSubstanceId, out var source) || source is null)
            return new ProcessSubstanceResult(false, "analyzed-source-required", "Processing requires an analyzed source substance.");
        if (!Catalog.ProcessingMappings.TryGetValue(source.CategoryId, out var mapping))
            return new ProcessSubstanceResult(false, "processing-mapping-missing", "No compatibility processing mapping exists.");
        if (!Catalog.Categories.TryGetValue(mapping.OutputCategoryId, out var outputCategory))
            return new ProcessSubstanceResult(false, "processing-output-missing", "The configured processing output category is missing.");

        var featureKey = new FeatureKey($"processed:{source.SubstanceId.Value}:{outputCategory.CategoryId.Value}");
        if (ledger.TryGetAnalyzed(featureKey, out var existing) && existing is not null)
            return new ProcessSubstanceResult(true, "already-processed", "The output already exists.", ToSnapshot(existing));

        var generationKey = StableIdentity.CreateGenerationKey(
            source.GenerationKey.Value,
            "processed",
            outputCategory.CategoryId.Value,
            SubstanceGenerationVersion.Current.ToString(CultureInfo.InvariantCulture));
        var density = Roll(outputCategory.PropertyRanges.Density, Random(generationKey, "survey-density"));
        var surveyed = new SurveyedSubstance(
            StableIdentity.CreateSubstanceId(generationKey),
            outputCategory.CategoryId,
            source.SectorKey,
            featureKey,
            outputCategory.DominantArchetype,
            outputCategory.Form,
            density,
            CreatePreAnalysisName(outputCategory, density, Random(generationKey, "survey-naming")),
            generationKey,
            SubstanceGenerationVersion.Current,
            request.ProcessedAtTick);
        var analyzed = CompleteAnalysis(surveyed, request.ProcessedAtTick);
        ledger.RecordAnalyzed(analyzed);
        return new ProcessSubstanceResult(true, "processed", "Processed substance created.", ToSnapshot(analyzed));
    }

    public BootstrapAnalyzedSubstanceResult BootstrapAnalyzed(
        SubstanceLedger ledger,
        BootstrapAnalyzedSubstanceRequest request)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(request);

        if (ledger.TryGetAnalyzed(request.FeatureKey, out var existing) && existing is not null)
            return new BootstrapAnalyzedSubstanceResult(true, "already-bootstrapped", "Identity already exists.", ToSnapshot(existing));

        if (!Catalog.Categories.TryGetValue(request.CategoryId, out var category))
        {
            return new BootstrapAnalyzedSubstanceResult(
                false,
                "unknown-category",
                $"Substance category '{request.CategoryId.Value}' was not found.");
        }

        var generationKey = StableIdentity.CreateGenerationKey(
            StableIdentity.UInt64(request.WorldSeed),
            request.SectorKey.ToString(),
            request.FeatureKey.Value,
            category.CategoryId.Value,
            SubstanceGenerationVersion.Current.ToString(CultureInfo.InvariantCulture),
            Catalog.ContentVersion,
            "bootstrap");
        var density = Roll(category.PropertyRanges.Density, Random(generationKey, "survey-density"));
        var surveyed = new SurveyedSubstance(
            StableIdentity.CreateSubstanceId(generationKey),
            category.CategoryId,
            request.SectorKey,
            request.FeatureKey,
            category.DominantArchetype,
            category.Form,
            density,
            CreatePreAnalysisName(category, density, Random(generationKey, "survey-naming")),
            generationKey,
            SubstanceGenerationVersion.Current,
            request.CreatedAtTick);
        var analyzed = CompleteAnalysis(surveyed, request.CreatedAtTick);
        ledger.RecordAnalyzed(analyzed);
        return new BootstrapAnalyzedSubstanceResult(true, "bootstrapped", "Analyzed identity created.", ToSnapshot(analyzed));
    }

    public SubstanceQueryResult GetSnapshot(SubstanceLedger ledger, SubstanceQuery query)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(query);

        if (ledger.TryGetAnalyzed(query.SubstanceId, out var analyzed) && analyzed is not null)
            return new SubstanceQueryResult(true, "analyzed", ToSnapshot(analyzed, query.AmbientTemperatureCelsius));
        if (ledger.TryGetSurveyed(query.SubstanceId, out var surveyed) && surveyed is not null)
            return new SubstanceQueryResult(true, "surveyed", ToSnapshot(surveyed));
        return new SubstanceQueryResult(false, "not-found");
    }

    private AnalyzedSubstance CompleteAnalysis(SurveyedSubstance surveyed, long analyzedAtTick)
    {
        if (!Catalog.Categories.TryGetValue(surveyed.CategoryId, out var category))
            throw new InvalidOperationException($"Category '{surveyed.CategoryId}' is missing.");
        if (!Catalog.GenerationProfiles.TryGetValue(surveyed.CategoryId, out var profile))
            throw new InvalidOperationException($"Generation profile '{surveyed.CategoryId}' is missing.");

        var composition = GenerateComposition(category, profile, surveyed.GenerationKey);
        var properties = GenerateProperties(category, surveyed.Density, composition, surveyed.GenerationKey);
        var type = ClassifyType(profile.Structure, composition);
        var transitions = GenerateThermalTransitions(category, properties.BondStrength);
        var name = CreateAnalyzedName(category, composition, properties.Purity);

        return new AnalyzedSubstance(
            surveyed.SubstanceId,
            surveyed.CategoryId,
            surveyed.SectorKey,
            surveyed.FeatureKey,
            surveyed.DominantArchetype,
            surveyed.Form,
            name,
            type,
            category.ThermalBehaviour,
            category.StandardState,
            transitions.Melting,
            transitions.Boiling,
            composition,
            properties,
            surveyed.GenerationKey,
            surveyed.SubstanceGenerationVersion,
            surveyed.SurveyedAtTick,
            analyzedAtTick);
    }

    private IReadOnlyList<SubstanceComponent> GenerateComposition(
        SubstanceCategoryDefinition category,
        SubstanceGenerationProfileDefinition profile,
        GenerationKey generationKey)
    {
        var purity = Roll(category.PropertyRanges.Purity, Random(generationKey, "composition-purity"));
        var archetypes = profile.ComponentArchetypes.ToList();
        if (archetypes.Count == 1 && purity < 0.999999d)
            archetypes.Add(archetypes[0]);

        var remaining = Math.Max(0d, 1d - purity);
        var components = new List<SubstanceComponent>(archetypes.Count);
        for (var index = 0; index < archetypes.Count; index++)
        {
            var fraction = index == 0
                ? (archetypes.Count == 1 ? 1d : purity)
                : remaining / (archetypes.Count - 1);
            var naming = GetNaming(archetypes[index]);
            var random = Random(generationKey, $"component-{index.ToString(CultureInfo.InvariantCulture)}");
            var root = naming.Roots[random.NextInt32(naming.Roots.Count)];
            components.Add(new SubstanceComponent(
                $"{generationKey.Value[..12]}-{index.ToString(CultureInfo.InvariantCulture)}",
                root,
                archetypes[index],
                fraction));
        }

        ValidateComposition(components);
        return components;
    }

    private SubstancePropertySet GenerateProperties(
        SubstanceCategoryDefinition category,
        double density,
        IReadOnlyList<SubstanceComponent> composition,
        GenerationKey generationKey)
    {
        var ranges = category.PropertyRanges;
        return new SubstancePropertySet(
            density,
            Roll(ranges.BondStrength, Random(generationKey, "property-bond-strength")),
            Roll(ranges.Reactivity, Random(generationKey, "property-reactivity")),
            Roll(ranges.ElectricalConductivity, Random(generationKey, "property-electrical-conductivity")),
            Roll(ranges.ThermalConductivity, Random(generationKey, "property-thermal-conductivity")),
            RollOptional(ranges.Toughness, Random(generationKey, "property-toughness")),
            Roll(ranges.EnergyContent, Random(generationKey, "property-energy-content")),
            Roll(ranges.Purity, Random(generationKey, "composition-purity")),
            Roll(ranges.Toxicity, Random(generationKey, "property-toxicity")),
            Roll(ranges.Corrosiveness, Random(generationKey, "property-corrosiveness")),
            Roll(ranges.NuclearStability, Random(generationKey, "property-nuclear-stability")),
            RollOptional(ranges.Viscosity, Random(generationKey, "property-viscosity")));
    }

    private static SubstanceType ClassifyType(
        CompositionStructure structure,
        IReadOnlyList<SubstanceComponent> composition) =>
        structure switch
        {
            CompositionStructure.Fundamental => SubstanceType.Element,
            CompositionStructure.ChemicallyBonded => SubstanceType.Compound,
            CompositionStructure.HomogeneousBlend
                when composition[0].Archetype == ElementArchetype.Metal => SubstanceType.Alloy,
            CompositionStructure.MatrixReinforced => SubstanceType.Composite,
            _ => SubstanceType.Mixture,
        };

    private static (double? Melting, double? Boiling) GenerateThermalTransitions(
        SubstanceCategoryDefinition category,
        double bondStrength)
    {
        if (category.ThermalBehaviour != ThermalBehaviour.ChangesState || category.ThermalRange is null)
            return (null, null);

        var thermal = category.ThermalRange;
        var melting = Lerp(thermal.MinimumMeltingPointCelsius, thermal.MaximumMeltingPointCelsius, bondStrength);
        var boiling = Lerp(thermal.MinimumBoilingPointCelsius, thermal.MaximumBoilingPointCelsius, bondStrength);
        boiling = Math.Max(boiling, melting + thermal.MinimumTransitionGapCelsius);
        return (melting, boiling);
    }

    private string CreatePreAnalysisName(
        SubstanceCategoryDefinition category,
        double density,
        DeterministicRandom random)
    {
        var naming = GetNaming(category.DominantArchetype);
        var texture = naming.Textures[random.NextInt32(naming.Textures.Count)];
        var visual = naming.Visuals[random.NextInt32(naming.Visuals.Count)];
        var weight = density < 0.4d ? " Light" : density >= 0.7d ? " Heavy" : string.Empty;
        return $"Unknown {texture} {visual}{weight} {category.DominantArchetype} {category.Form}";
    }

    private static string CreateAnalyzedName(
        SubstanceCategoryDefinition category,
        IReadOnlyList<SubstanceComponent> composition,
        double purity)
    {
        var quality = purity switch
        {
            < 0.35d => "Trace",
            < 0.60d => "Mixed",
            < 0.90d => "Rich",
            _ => "Pure",
        };
        var secondary = composition.Count > 1 ? $"{composition[1].NameRoot} " : string.Empty;
        return $"{quality} {secondary}{composition[0].NameRoot} {category.Form}";
    }

    private ArchetypeNamingDefinition GetNaming(ElementArchetype archetype) =>
        Catalog.Naming.TryGetValue(archetype, out var naming)
            ? naming
            : throw new InvalidOperationException($"Naming data for archetype '{archetype}' is missing.");

    private AnalyzedSubstanceSnapshot ToSnapshot(
        AnalyzedSubstance substance,
        double ambientTemperatureCelsius = StandardAmbientTemperatureCelsius)
    {
        var properties = substance.Properties;
        return new AnalyzedSubstanceSnapshot(
            substance.SubstanceId,
            substance.CategoryId,
            substance.Name,
            substance.DominantArchetype,
            substance.Form,
            substance.SubstanceType,
            ResolveState(substance, ambientTemperatureCelsius),
            substance.ThermalBehaviour,
            substance.MeltingPointCelsius,
            substance.BoilingPointCelsius,
            substance.Composition,
            properties,
            properties.EnergyContent >= _fuelThreshold,
            properties.Purity >= _refinementThreshold,
            CalculateInsulationRating(properties),
            Math.Clamp(properties.BondStrength + properties.Reactivity - properties.Purity, 0d, 1d));
    }

    private static SurveyedSubstanceSnapshot ToSnapshot(SurveyedSubstance substance) =>
        new(
            substance.SubstanceId,
            substance.PreAnalysisName,
            substance.DominantArchetype,
            substance.Form,
            substance.Density);

    private static SurveyedSubstanceSnapshot ToSurveyedSnapshot(AnalyzedSubstance substance) =>
        new(
            substance.SubstanceId,
            $"Known {substance.DominantArchetype} {substance.Form}",
            substance.DominantArchetype,
            substance.Form,
            substance.Properties.Density);

    private SubstanceState ResolveState(AnalyzedSubstance substance, double ambientTemperatureCelsius)
    {
        if (!double.IsFinite(ambientTemperatureCelsius))
            throw new ArgumentOutOfRangeException(nameof(ambientTemperatureCelsius));
        if (ambientTemperatureCelsius >= _plasmaThresholdCelsius)
            return SubstanceState.Plasma;
        if (substance.MeltingPointCelsius is { } melting && substance.BoilingPointCelsius is { } boiling)
        {
            if (ambientTemperatureCelsius >= boiling)
                return SubstanceState.Gas;
            if (ambientTemperatureCelsius >= melting)
                return SubstanceState.Liquid;
            return SubstanceState.Solid;
        }

        return substance.StandardState switch
        {
            StandardState.Liquid => SubstanceState.Liquid,
            StandardState.Gas => SubstanceState.Gas,
            _ => SubstanceState.Solid,
        };
    }

    private static double? CalculateInsulationRating(SubstancePropertySet properties) =>
        Math.Clamp(((1d - properties.ElectricalConductivity) + (1d - properties.ThermalConductivity)) / 2d, 0d, 1d);

    private static void ValidateComposition(IReadOnlyList<SubstanceComponent> composition)
    {
        if (composition.Count == 0)
            throw new InvalidOperationException("A generated composition cannot be empty.");
        if (composition.Any(component => !double.IsFinite(component.Fraction) || component.Fraction <= 0d))
            throw new InvalidOperationException("Composition fractions must be finite and positive.");
        if (Math.Abs(composition.Sum(component => component.Fraction) - 1d) > 1e-9)
            throw new InvalidOperationException("Composition fractions must sum to 1.");
    }

    private static DeterministicRandom Random(GenerationKey key, string stream) =>
        new(StableIdentity.DeriveSeed(key, stream));

    private static double Roll(PropertyRange range, DeterministicRandom random) =>
        range.Min + ((range.Max - range.Min) * random.NextDouble());

    private static double? RollOptional(PropertyRange? range, DeterministicRandom random) =>
        range is null ? null : Roll(range, random);

    private static double Lerp(double min, double max, double value) => min + ((max - min) * value);

    private static double ValidateThreshold(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value is < 0d or > 1d)
            throw new ArgumentOutOfRangeException(parameterName);
        return value;
    }

    private static SurveySubstanceResult AcceptedSurvey(SurveyedSubstanceSnapshot substance, string code) =>
        new(true, code, "Substance survey is available.", substance);

    private static SurveySubstanceResult RejectedSurvey(string code, string message) =>
        new(false, code, message);

    private static AnalyzeSubstanceResult AcceptedAnalysis(AnalyzedSubstanceSnapshot substance, string code) =>
        new(true, code, "Substance analysis is available.", substance);

    private static AnalyzeSubstanceResult RejectedAnalysis(string code, string message) =>
        new(false, code, message);
}
