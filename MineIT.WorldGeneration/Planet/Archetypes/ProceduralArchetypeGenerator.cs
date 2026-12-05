using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.SolarSystem;

namespace MineIT.WorldGeneration.Planet.Archetypes;

public sealed class ProceduralArchetypeGenerator : IPlanetArchetypeSource
{
    private readonly PlanetArchetypeGenerationContext _context;

    public ProceduralArchetypeGenerator(PlanetArchetypeGenerationContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public PlanetArchetypeAttributes Generate(int planetSeed) =>
        GenerateInternal(_context, planetSeed, preDerivedOverrides: null, postDerivedOverrides: null);

    public static PlanetArchetypeAttributes Generate(PlanetArchetypeGenerationContext context, int planetSeed) =>
        GenerateInternal(context, planetSeed, preDerivedOverrides: null, postDerivedOverrides: null);

    public static PlanetArchetypeAttributes Generate(
        PlanetArchetypeGenerationContext context,
        int planetSeed,
        ArchetypePreDerivedOverrides? preDerivedOverrides) =>
        GenerateInternal(context, planetSeed, preDerivedOverrides, postDerivedOverrides: null);

    public static PlanetArchetypeAttributes Generate(
        PlanetArchetypeGenerationContext context,
        int planetSeed,
        ArchetypePreDerivedOverrides? preDerivedOverrides,
        ArchetypePostDerivedOverrides? postDerivedOverrides) =>
        GenerateInternal(context, planetSeed, preDerivedOverrides, postDerivedOverrides);

    private static PlanetArchetypeAttributes GenerateInternal(
        PlanetArchetypeGenerationContext context,
        int planetSeed,
        ArchetypePreDerivedOverrides? preDerivedOverrides,
        ArchetypePostDerivedOverrides? postDerivedOverrides)
    {
        var climate = DeterminedAttributesCalculator.ComputeClimate(context);
        var state = new ArchetypeGenerationState
        {
            PlanetAgeGa = DeterminedAttributesCalculator.ResolvePlanetAgeGa(context),
            ThermalClass = climate.ThermalClass,
            BaseTemperatureC = (float)climate.BaseTemperatureC,
            RadiusKm = context.Header.RadiusKm,
            OrbitZone = context.Header.OrbitZone,
            PlanetVolatileBias = context.Header.PlanetVolatileBias,
            PlanetCarbonBias = context.Header.PlanetCarbonBias,
            PlanetSulphurBias = context.Header.PlanetSulphurBias,
        };

        var tables = context.Generation.PlanetRolls;
        PlanetArchetypeRollExecutor.ExecuteConstrainedRolls(state, context.Header, tables, planetSeed);
        PlanetArchetypeRollExecutor.ExecuteRandomRolls(state, tables, planetSeed);
        preDerivedOverrides?.ApplyTo(state);
        var derivedChains = context.DerivedChains ?? PlanetDerivedChainTuning.Default;
        DerivedArchetypePropertyCalculator.Compute(state, derivedChains);
        postDerivedOverrides?.ApplyTo(state);
        if (postDerivedOverrides?.TectonicActivity is not null)
            DerivedArchetypePropertyCalculator.RecomputeGeologyFromTectonicActivity(state, derivedChains.ChainA);

        return ArchetypeAttributeMapper.ToAttributes(state);
    }
}
