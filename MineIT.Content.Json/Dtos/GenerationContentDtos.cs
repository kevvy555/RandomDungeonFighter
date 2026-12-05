namespace MineIT.Content.Json.Dtos;

using System.Text.Json.Serialization;
using MineIT.WorldGeneration.Planet.Profiles;

public sealed record GenerationContentManifestDto
{
    public string ContentVersion { get; init; } = "0.0.0";

    public List<string> Sections { get; init; } = [];
}

public sealed record GenerationRangeDto
{
    public double Min { get; init; }

    public double Max { get; init; }
}

public sealed record GenerationUniverseTablesFileDto
{
    public List<string> UniverseNamePrefixes { get; init; } = [];

    public List<string> UniverseNameMiddles { get; init; } = [];

    public List<string> UniverseNameSuffixes { get; init; } = [];

    public Dictionary<string, int> AgeRangeWeights { get; init; } = [];

    public Dictionary<string, int> SizeClassWeights { get; init; } = [];

    public Dictionary<string, GenerationRangeDto> AgeBandRangesGa { get; init; } = [];

    public Dictionary<string, double> SizeClassVolatilityModifiers { get; init; } = [];

    public Dictionary<string, double> AgeVolatileModifiers { get; init; } = [];

    public Dictionary<string, double> AgeChemistryModifiers { get; init; } = [];

    public GenerationRangeDto VolatilityBaseRange { get; init; } = new();

    public GenerationRangeDto GalaxyCountBiasRange { get; init; } = new();

    public Dictionary<string, GenerationRangeDto> GalaxyGroupCountRanges { get; init; } = [];
}

public sealed record GenerationGalaxyTablesFileDto
{
    public List<string> GalaxyNamePrefixes { get; init; } = [];

    public List<string> GalaxyNameCores { get; init; } = [];

    public List<string> GalaxyNameSuffixes { get; init; } = [];

    public Dictionary<string, int> GalaxyTypeWeights { get; init; } = [];

    public Dictionary<string, int> SectorGalaxyCountWeights { get; init; } = [];

    public Dictionary<string, int> AgeBandWeights { get; init; } = [];

    public Dictionary<string, GenerationRangeDto> TypeDiameterLightYearsRanges { get; init; } = [];

    public Dictionary<string, Dictionary<string, int>> SectorGalaxyCountBySizeClass { get; init; } = [];

    public GenerationRangeDto SectorCountRange { get; init; } = new();

    public GenerationRangeDto HabitabilityBiasRange { get; init; } = new();

    public double RichnessBlendFactor { get; init; } = 0.35;
}

public sealed record GenerationSolarSystemTablesFileDto
{
    public List<string> SystemNamePrefixes { get; init; } = [];

    public List<string> SystemNameMiddles { get; init; } = [];

    public List<string> SystemNameSuffixes { get; init; } = [];

    public int StarCount { get; init; } = 1;

    public Dictionary<string, int> SystemAgeBandWeights { get; init; } = [];

    public Dictionary<string, Dictionary<string, double>> GalaxyAgeBandSystemAgeBias { get; init; } = [];

    public Dictionary<string, int> StarSystemTypeWeights { get; init; } = [];

    public Dictionary<string, Dictionary<string, double>> GalaxyAgeBandSystemTypeModifiers { get; init; } = [];

    public Dictionary<string, GenerationRangeDto> StarSystemTypePlanetCountRanges { get; init; } = [];

    public Dictionary<string, int> SystemCountWeights { get; init; } = [];

    public Dictionary<string, int> ResourceBiasWeights { get; init; } = [];

    public Dictionary<string, double> ResourceBiasNormByOutcome { get; init; } = [];

    public Dictionary<string, Dictionary<string, int>> PrimaryStarTypeWeightsByGalaxyAgeBand { get; init; } = [];

    public Dictionary<string, Dictionary<string, double>> UniverseAgeRangeStarModifiers { get; init; } = [];

    public Dictionary<string, Dictionary<string, double>> StarSystemTypeStarModifiers { get; init; } = [];

    public Dictionary<string, double> StarLuminositySolarUnits { get; init; } = [];

    public Dictionary<string, double> StarSystemTypeVolatileModifiers { get; init; } = [];

    public Dictionary<string, double> StarSystemTypeCarbonModifiers { get; init; } = [];

    public Dictionary<string, double> StarSystemTypeSulphurModifiers { get; init; } = [];

    public Dictionary<string, double> OrbitZoneVolatileModifiers { get; init; } = [];

    public Dictionary<string, double> OrbitZoneCarbonModifiers { get; init; } = [];

    public Dictionary<string, double> OrbitZoneSulphurModifiers { get; init; } = [];

    public Dictionary<string, double> PlanetTypeHintVolatileModifiers { get; init; } = [];

    public Dictionary<string, double> PlanetTypeHintCarbonModifiers { get; init; } = [];

    public Dictionary<string, double> PlanetTypeHintSulphurModifiers { get; init; } = [];

    public Dictionary<string, GenerationRangeDto> RadiusKmRangesByPlanetTypeHint { get; init; } = [];

    public Dictionary<string, double> InnerFloorScaleBySystemType { get; init; } = [];

    public Dictionary<string, double> OuterCapScaleBySystemType { get; init; } = [];

    public Dictionary<string, int> AsteroidBeltCountWeights { get; init; } = [];

    public GenerationRangeDto DefaultEccentricityRange { get; init; } = new();

    public GenerationRangeDto HighEccentricityRange { get; init; } = new();

    public List<string> HighEccentricitySystemTypes { get; init; } = [];

    public GenerationRangeDto RotationSpinRatioRange { get; init; } = new();

    public GenerationRangeDto RotationHoursRange { get; init; } = new();

    public double AsteroidBeltChance { get; init; } = 0.15;

    public double OuterOrbitCapAu { get; init; } = 50d;

    public double HabitableRichWeightBase { get; init; } = 10d;

    public List<string> AllowedBodyKinds { get; init; } = ["RockyPlanet"];
}

public sealed record GenerationPlanetConstrainedRollDto
{
    public string Property { get; init; } = string.Empty;

    public string Condition { get; init; } = string.Empty;

    public Dictionary<string, int> Weights { get; init; } = [];
}

public sealed record GenerationPlanetRandomRollDto
{
    public string Property { get; init; } = string.Empty;

    public GenerationRangeDto Range { get; init; } = new();
}

public sealed record GenerationPlanetConstrainedBranchDto
{
    public string Property { get; init; } = string.Empty;

    public string Condition { get; init; } = string.Empty;

    public GenerationRangeDto Range { get; init; } = new();

    public string? SkewSource { get; init; }

    public double SkewScale { get; init; }
}

public sealed record GenerationPlanetRollTablesFileDto
{
    public List<GenerationPlanetConstrainedBranchDto> ConstrainedBranches { get; init; } = [];

    public List<GenerationPlanetConstrainedRollDto> ConstrainedRolls { get; init; } = [];

    public List<GenerationPlanetRandomRollDto> RandomRolls { get; init; } = [];
}

public sealed record GenerationPlanetTypeCentroidsFileDto
{
    public Dictionary<string, Dictionary<string, double>> Centroids { get; init; } = [];
}

public sealed record GenerationElevationTablesFileDto
{
    public Dictionary<string, int> BoundaryTypeWeights { get; init; } = [];
}

public sealed record GenerationSurfaceEnumRowDto
{
    public string Id { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string? Notes { get; init; }
}

public sealed record GenerationSurfaceEnumsFileDto
{
    public List<GenerationSurfaceEnumRowDto> Landforms { get; init; } = [];

    public List<GenerationSurfaceEnumRowDto> Biomes { get; init; } = [];
}

public sealed record GenerationFeatureFlagsTuningDto
{
    [JsonPropertyName(GenerationFeatureFlagKeys.HeightDomainWarp)]
    public bool EnableHeightDomainWarp { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightContinentalMacro)]
    public bool EnableHeightContinentalMacro { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightHills)]
    public bool EnableHeightHills { get; init; }

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightBroadHills)]
    public bool EnableHeightBroadHills { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightRollingHills)]
    public bool EnableHeightRollingHills { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightLocalHills)]
    public bool EnableHeightLocalHills { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightHillRegions)]
    public bool EnableHeightHillRegions { get; init; }

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightHillCountryBillow)]
    public bool EnableHeightHillCountry { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightHillCountryMicroRelief)]
    public bool EnableHeightHillCountryMicroRelief { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightSurfaceRoughness)]
    public bool EnableHeightSurfaceRoughness { get; init; }

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightVolcanicShelfDampening)]
    public bool EnableHeightVolcanicShelfDampening { get; init; }

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightProceduralMountains)]
    public bool EnableHeightProceduralMountains { get; init; }

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightProceduralBasins)]
    public bool EnableHeightProceduralBasins { get; init; }

    [JsonPropertyName(GenerationFeatureFlagKeys.ElevationPlacedMountains)]
    public bool EnableElevationPlacedMountains { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.ElevationPlacedBasins)]
    public bool EnableElevationPlacedBasins { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.HeightSeaLevelCalibration)]
    public bool EnableHeightSeaLevelCalibration { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanTectonicLayout)]
    public bool EnableOceanTectonicLayout { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanOpenWater)]
    public bool EnableOceanOpenWater { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanShelfDepth)]
    public bool EnableOceanShelfDepth { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanSlopeDepth)]
    public bool EnableOceanSlopeDepth { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanAbyssalPlain)]
    public bool EnableOceanAbyssalPlain { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanNearshoreSandPlain)]
    public bool EnableOceanNearshoreSandPlain { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanTectonicBathymetry)]
    public bool EnableOceanTectonicBathymetry { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanBasinConnectivity)]
    public bool EnableOceanBasinConnectivity { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.ClimateHydrology)]
    public bool EnableClimateHydrology { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.InlandHydrologyLakes)]
    public bool EnableInlandHydrologyLakes { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.InlandHydrologyRivers)]
    public bool EnableInlandHydrologyRivers { get; init; }

    [JsonPropertyName(GenerationFeatureFlagKeys.SurfaceLandformBiomes)]
    public bool EnableSurfaceLandformBiomes { get; init; }

    [JsonPropertyName(GenerationFeatureFlagKeys.SurfaceBiomeCalibration)]
    public bool EnableSurfaceBiomeCalibration { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanLandform)]
    public bool EnableOceanLandform { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.OceanWaterMesh)]
    public bool EnableOceanWaterMesh { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.DecorationForestVegetation)]
    public bool EnableDecorationForestVegetation { get; init; } = true;

    [JsonPropertyName(GenerationFeatureFlagKeys.DecorationSurfaceRocks)]
    public bool EnableDecorationSurfaceRocks { get; init; } = true;
}

public sealed record GenerationRenderingTuningDto
{
    public string DefaultTerrainRenderMode { get; init; } = "HeightReviewGrey";

    public double HeightReviewMinMeters { get; init; } = -8000;

    public double HeightReviewMaxMeters { get; init; } = 9000;

    public double SeaLevelHighlightMeters { get; init; }

    public bool ShowWaterMesh { get; init; } = true;

    public bool ShowForestVegetation { get; init; }
}
