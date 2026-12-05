namespace MineIT.WorldGeneration.Planet.Derived;

public sealed record PlanetDerivedChainTuning
{
    public float TemperateLatitudeStrengthFloor { get; init; } = 30f;
    public PlanetDerivedChainATuning ChainA { get; init; } = new();
    public PlanetDerivedChainBTuning ChainB { get; init; } = new();
    public PlanetDerivedChainDTuning ChainD { get; init; } = new();
    public PlanetDerivedChainETuning ChainE { get; init; } = new();
    public PlanetLifeFeasibilityTuning LifeFeasibility { get; init; } = new();
    public PlanetProvisionalSeaLevelTuning ProvisionalSeaLevel { get; init; } = new();
    public PlanetSizeTuning PlanetSize { get; init; } = new();

    public static PlanetDerivedChainTuning Default { get; } = new();
}

public sealed record PlanetDerivedChainATuning
{
    public float HeatInternalWeight { get; init; } = 0.45f;
    public float HeatVolcanismWeight { get; init; } = 0.35f;
    public float SizeFactorBase { get; init; } = 0.7f;
    public float SizeFactorScale { get; init; } = 0.003f;
    public float AgeDecayMin { get; init; } = 0.15f;
    public float AgeDecayDivisor { get; init; } = 10f;
    public float CrustThicknessBase { get; init; } = 55f;
    public float CrustThicknessMobilityScale { get; init; } = 35f;
    public float CrustThicknessSizeScale { get; init; } = 0.08f;
    public float CrustThicknessMin { get; init; } = 15f;
    public float CrustThicknessMax { get; init; } = 80f;
    public float CrustComplexityTectonicWeight { get; init; } = 0.35f;
    public float CrustComplexityVolcanismWeight { get; init; } = 0.25f;
    public float CrustComplexityRadioactiveWeight { get; init; } = 0.20f;
    public float CrustComplexityThinCrustWeight { get; init; } = 0.4f;
    public float MountainTectonicWeight { get; init; } = 0.40f;
    public float MountainComplexityWeight { get; init; } = 0.30f;
    public float MountainVolcanismWeight { get; init; } = 0.30f;
    public float GravityCompressBase { get; init; } = 1f;
    public float GravityCompressScale { get; init; } = 0.002f;
    public float GravityCompressMin { get; init; } = 0.5f;
}

public sealed record PlanetDerivedChainBTuning
{
    public float ReactivityVolcanismWeight { get; init; } = 0.55f;
    public float ReactivitySulphurWeight { get; init; } = 0.45f;
    public float ToxicitySulphurWeight { get; init; } = 0.40f;
    public float ToxicityVolcanismWeight { get; init; } = 0.35f;
    public float ToxicityCarbonWeight { get; init; } = 0.25f;
}

public sealed record PlanetDerivedChainDTuning
{
    public float TemperatureVariationThinAtmoScale { get; init; } = 60f;
    public float TemperatureVariationVolcanismWeight { get; init; } = 0.25f;
    public float TemperatureVariationAbsTempScale { get; init; } = 0.08f;
    public float ElevationCoolingAtmoScale { get; init; } = 0.85f;
    public float LatitudeTempThinAtmoWeight { get; init; } = 0.45f;
    public float LatitudeTempAbsTempScale { get; init; } = 0.12f;
    public float RegionalTempVolcanismWeight { get; init; } = 0.35f;
    public float RegionalTempComplexityWeight { get; init; } = 0.25f;
    public float RegionalTempLiquidWeight { get; init; } = 0.10f;
    public float RegionalTempAtmoWeight { get; init; } = 0.15f;
    public float GreenhouseAtmoWeight { get; init; } = 0.45f;
    public float GreenhouseCarbonWeight { get; init; } = 0.35f;
    public float GreenhouseMaxC { get; init; } = 120f;
    public float PhotosyntheticVigorWeight { get; init; } = 0.70f;
    public float PhotosyntheticAtmoWeight { get; init; } = 0.10f;
    public float OxygenTemperatePhotoWeight { get; init; } = 0.70f;
    public float OxygenTemperateAtmoWeight { get; init; } = 0.10f;
    public float OxygenColdHotPhaseWeight { get; init; } = 0.35f;
    public float OxygenColdPhaseWeight { get; init; } = 0.85f;
    public float OxygenBaseScale { get; init; } = 10f;
}

public sealed record PlanetDerivedChainETuning
{
    public float GravityEarthG { get; init; } = 0.00981f;
    public float GravityEarthRadiusKm { get; init; } = 6371f;
    public float GravityMin { get; init; } = 0.01f;
    public float GravityMax { get; init; } = 30f;
}

public sealed record PlanetLifeFeasibilityTuning
{
    public float TemperatureTermOffset { get; init; } = 20f;
    public float TemperatureTermDivisor { get; init; } = 80f;
    public float TemperatureTermWeight { get; init; } = 0.45f;
    public float LiquidTermWeight { get; init; } = 0.35f;
    public float AtmoTermWeight { get; init; } = 0.20f;
}

public sealed record PlanetProvisionalSeaLevelTuning
{
    public float LiquidBase { get; init; } = 0.10f;
    public float LiquidScale { get; init; } = 0.80f;
    public float ReliefVariationDivisor { get; init; } = 200f;
    public float ReliefFactorMin { get; init; } = 0.5f;
    public float MinLevel { get; init; } = 0.05f;
    public float MaxLevel { get; init; } = 0.98f;
}

public sealed record PlanetSizeTuning
{
    public double RadiusMinKm { get; init; } = 500d;
    public double RadiusMaxKm { get; init; } = 12000d;
}

public sealed record UniverseGenerationTuning
{
    public double DefaultMetallicity { get; init; } = 0.5;

    public static UniverseGenerationTuning Default { get; } = new();
}

public sealed record GalaxyGenerationTuning
{
    public double RichnessBlendFactor { get; init; } = 0.35;

    public static GalaxyGenerationTuning Default { get; } = new();
}
