using System.Text.Json;
using MineIT.WorldGeneration.Planet.Calibration;
using MineIT.WorldGeneration.Planet.Create;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Planet.Profiles;

namespace WorldEngine.Generation;

/// <summary>Loads the imported MineIT generation sections directly into their engine-neutral contracts.
/// Mirrors PlanetCreateTuningMapper without importing unrelated MineIT game rules.</summary>
public static class GenerationTuningLoader
{
    // Original numbered source keys are not CLR property names. Preserve the source
    // GameTuning defaults for omitted keys and the domain's dependency enforcement.
    private static TerrainGenerationFeatureFlags ReadFeatureFlags(string path)
    {
        using var json=JsonDocument.Parse(File.ReadAllText(path));
        if(json.RootElement.ValueKind!=JsonValueKind.Object)throw new InvalidDataException("Feature flags must be an object.");
        bool Flag(string key,bool fallback=true)=>json.RootElement.TryGetProperty(key,out var value)?value.GetBoolean():fallback;
        return new TerrainGenerationFeatureFlags
        {
            EnableHeightDomainWarp=Flag("1_enable_Height_DomainWarp"),
            EnableHeightContinentalMacro=Flag("2_enable_Height_ContinentalMacro"),
            EnableHeightHills=Flag("3_enable_Height_Hills",false),
            EnableHeightBroadHills=Flag("3a_enable_Height_BroadHills_needs_3"),
            EnableHeightRollingHills=Flag("3b_enable_Height_RollingHills_needs_3"),
            EnableHeightLocalHills=Flag("3c_enable_Height_LocalHills_needs_3"),
            EnableHeightHillRegions=Flag("4_enable_Height_HillRegions_needs_3",false),
            EnableHeightHillCountry=Flag("4a_enable_Height_HillCountryBillow_needs_4"),
            EnableHeightHillCountryMicroRelief=Flag("4b_enable_Height_HillCountryMicroRelief_needs_4a"),
            EnableHeightSurfaceRoughness=Flag("5_enable_Height_SurfaceRoughness",false),
            EnableHeightVolcanicShelfDampening=Flag("6_enable_Height_VolcanicShelfDampening_needs_3",false),
            EnableHeightProceduralMountains=Flag("7_enable_Height_ProceduralMountains",false),
            EnableHeightProceduralBasins=Flag("8_enable_Height_ProceduralBasins",false),
            EnableElevationPlacedMountains=Flag("9_enable_Elevation_PlacedMountains"),
            EnableElevationPlacedBasins=Flag("10_enable_Elevation_PlacedBasins_needs_9"),
            EnableHeightSeaLevelCalibration=Flag("11_enable_Height_SeaLevelCalibration_needs_2"),
            EnableOceanTectonicLayout=Flag("12_enable_Ocean_TectonicLayout"),
            EnableOceanOpenWater=Flag("13_enable_Ocean_OpenWater_needs_2_20"),
            EnableOceanShelfDepth=Flag("14_enable_Ocean_ShelfDepth_needs_13"),
            EnableOceanSlopeDepth=Flag("15_enable_Ocean_SlopeDepth_needs_13"),
            EnableOceanAbyssalPlain=Flag("16_enable_Ocean_AbyssalPlain_needs_13"),
            EnableOceanNearshoreSandPlain=Flag("17_enable_Ocean_NearshoreSandPlain_needs_13"),
            EnableOceanTectonicBathymetry=Flag("18_enable_Ocean_TectonicBathymetry_needs_12_13"),
            EnableOceanBasinConnectivity=Flag("19_enable_Ocean_BasinConnectivity_needs_10_13"),
            EnableClimateHydrology=Flag("20_enable_Climate_Hydrology"),
            EnableInlandHydrologyLakes=Flag("20a_enable_Inland_HydrologyLakes_needs_20"),
            EnableInlandHydrologyRivers=Flag("20b_enable_Inland_HydrologyRivers_needs_20a",false),
            EnableSurfaceLandformBiomes=Flag("21_enable_Surface_LandformBiomes_needs_20",false),
            EnableSurfaceBiomeCalibration=Flag("22_enable_Surface_BiomeCalibration_needs_21"),
            EnableOceanLandform=Flag("23_enable_Ocean_Landform_needs_13_21"),
            EnableOceanWaterMesh=Flag("24_enable_Ocean_WaterMesh_needs_13"),
            EnableDecorationForestVegetation=Flag("25_enable_Decoration_ForestVegetation_needs_21"),
            EnableDecorationSurfaceRocks=Flag("26_enable_Decoration_SurfaceRocks_needs_21")
        }.WithDependenciesEnforced();
    }

    public static PlanetCreateTuning Load(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        var options=new JsonSerializerOptions {PropertyNameCaseInsensitive=true};
        T Read<T>(string name) where T:class
        {
            var path=Path.Combine(root,name);
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path),options)
                ??throw new InvalidDataException("Empty generation tuning section: "+path);
        }
        var derived=Read<PlanetDerivedChainTuning>("generation-planet.json");
        if(derived.ChainA is null||derived.ChainB is null||derived.ChainD is null||derived.ChainE is null||
           derived.LifeFeasibility is null||derived.ProvisionalSeaLevel is null||derived.PlanetSize is null)
            throw new InvalidDataException("Planet derived tuning contains null sections.");
        var elevation=Read<SeaLevelCalibrationTuning>("generation-elevation.json");
        if(elevation.SamplesPerFace<=0)throw new InvalidDataException("Sea calibration requires positive samples per face.");
        return new PlanetCreateTuning
        {
            FeatureFlags=ReadFeatureFlags(Path.Combine(root,"generation-feature-flags.json")),
            SeaLevelCalibration=elevation,
            Universe=Read<UniverseGenerationTuning>("generation-universe.json"),
            Galaxy=Read<GalaxyGenerationTuning>("generation-galaxy.json"),
            DerivedChains=derived
        };
    }
}
