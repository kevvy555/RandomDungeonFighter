namespace MineIT.WorldGeneration.Planet.Profiles;

/// <summary>
/// JSON keys for <c>generation-feature-flags.json</c>. Numbered keys encode pipeline order;
/// <c>_needs_X_Y</c> suffixes document dependencies (enforced in <see cref="TerrainGenerationFeatureFlags.WithDependenciesEnforced"/>).
/// </summary>
public static class GenerationFeatureFlagKeys
{
    public const string HeightDomainWarp = "1_enable_Height_DomainWarp";
    public const string HeightContinentalMacro = "2_enable_Height_ContinentalMacro";
    public const string HeightHills = "3_enable_Height_Hills";
    public const string HeightBroadHills = "3a_enable_Height_BroadHills_needs_3";
    public const string HeightRollingHills = "3b_enable_Height_RollingHills_needs_3";
    public const string HeightLocalHills = "3c_enable_Height_LocalHills_needs_3";
    public const string HeightHillRegions = "4_enable_Height_HillRegions_needs_3";
    public const string HeightHillCountryBillow = "4a_enable_Height_HillCountryBillow_needs_4";
    public const string HeightHillCountryMicroRelief = "4b_enable_Height_HillCountryMicroRelief_needs_4a";
    public const string HeightSurfaceRoughness = "5_enable_Height_SurfaceRoughness";
    public const string HeightVolcanicShelfDampening = "6_enable_Height_VolcanicShelfDampening_needs_3";
    public const string HeightProceduralMountains = "7_enable_Height_ProceduralMountains";
    public const string HeightProceduralBasins = "8_enable_Height_ProceduralBasins";
    public const string ElevationPlacedMountains = "9_enable_Elevation_PlacedMountains";
    public const string ElevationPlacedBasins = "10_enable_Elevation_PlacedBasins_needs_9";
    public const string HeightSeaLevelCalibration = "11_enable_Height_SeaLevelCalibration_needs_2";
    public const string OceanTectonicLayout = "12_enable_Ocean_TectonicLayout";
    public const string OceanOpenWater = "13_enable_Ocean_OpenWater_needs_2_20";
    public const string OceanShelfDepth = "14_enable_Ocean_ShelfDepth_needs_13";
    public const string OceanSlopeDepth = "15_enable_Ocean_SlopeDepth_needs_13";
    public const string OceanAbyssalPlain = "16_enable_Ocean_AbyssalPlain_needs_13";
    public const string OceanNearshoreSandPlain = "17_enable_Ocean_NearshoreSandPlain_needs_13";
    public const string OceanTectonicBathymetry = "18_enable_Ocean_TectonicBathymetry_needs_12_13";
    public const string OceanBasinConnectivity = "19_enable_Ocean_BasinConnectivity_needs_10_13";
    public const string ClimateHydrology = "20_enable_Climate_Hydrology";
    public const string InlandHydrologyLakes = "20a_enable_Inland_HydrologyLakes_needs_20";
    public const string InlandHydrologyRivers = "20b_enable_Inland_HydrologyRivers_needs_20a";
    public const string SurfaceLandformBiomes = "21_enable_Surface_LandformBiomes_needs_20";
    public const string SurfaceBiomeCalibration = "22_enable_Surface_BiomeCalibration_needs_21";
    public const string OceanLandform = "23_enable_Ocean_Landform_needs_13_21";
    public const string OceanWaterMesh = "24_enable_Ocean_WaterMesh_needs_13";
    public const string DecorationForestVegetation = "25_enable_Decoration_ForestVegetation_needs_21";
    public const string DecorationSurfaceRocks = "27_enable_Decoration_SurfaceRocks_needs_21";
}
