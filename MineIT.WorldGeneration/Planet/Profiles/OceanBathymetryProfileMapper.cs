namespace MineIT.WorldGeneration.Planet.Profiles;

/// <summary>
/// Stage 1.4a continuous ocean profile mapping. See Stage 1.4 Rules § Ocean profile.
/// </summary>
public static class OceanBathymetryProfileMapper
{
    public static OceanBathymetryProfile Map(PlanetGenerationProfile profile, float gravityG, float tectonicActivity) =>
        Map(
            profile.Elevation.ContinentalHeightVariation,
            profile.Moisture.MoistureLevel,
            profile.Moisture.WaterPresence,
            profile.Geology.CrustComplexity,
            tectonicActivity,
            gravityG);

    public static OceanBathymetryProfile Map(
        float continentalHeightVariation,
        float moistureLevel,
        float liquidAmount,
        float crustThickness,
        float tectonicActivity,
        float gravityG)
    {
        var inventoryNorm = Math.Clamp(liquidAmount, 0f, 1f);
        var gravityMs2 = gravityG * 9.8f;
        var gravityCompress = Lerp(1.0d, 0.85d, Math.Clamp((gravityMs2 - 9.8d) / 20d, 0d, 1d));

        var provisionalDepth = Lerp(400d, 11_600d, inventoryNorm) * gravityCompress;
        var depthClass = ClassifyFromDepthKm(provisionalDepth / 1000d);
        var depthCap = DepthClassCap(depthClass);
        var oceanMaxRockyDepthMeters = provisionalDepth * depthCap;
        depthClass = ClassifyFromDepthKm(oceanMaxRockyDepthMeters / 1000d);

        var shelfWidth = Lerp(100_000d, 300_000d, continentalHeightVariation)
            * Lerp(0.90d, 1.10d, Math.Clamp(crustThickness / 0.80d, 0d, 1d));
        var shelfMaxDepth = Lerp(100d, 300d, moistureLevel);
        var slopeDepth = Lerp(600d, 3_400d, tectonicActivity);
        var plainBaseline = Lerp(2_500d, 5_500d, inventoryNorm)
            * Lerp(0.7d, 1.0d, oceanMaxRockyDepthMeters / 6_000d);
        var abyssalWavelength = Lerp(60_000d, 100_000d, moistureLevel);
        var ridgeRelief = Lerp(100d, 2_300d, tectonicActivity);
        var trenchExtra = Lerp(1_200d, 4_800d, tectonicActivity) * Lerp(0.75d, 1.0d, inventoryNorm);
        var nearshoreWidth = Lerp(5_000d, 80_000d, moistureLevel)
            * Lerp(0.3d, 0.6d, shelfWidth / 200_000d);

        return new OceanBathymetryProfile(
            depthClass,
            MapSeafloorBaseType(depthClass),
            oceanMaxRockyDepthMeters,
            shelfWidth,
            shelfMaxDepth,
            slopeDepth,
            plainBaseline,
            abyssalWavelength,
            ridgeRelief,
            trenchExtra,
            nearshoreWidth);
    }

    internal static OceanDepthClass ClassifyFromDepthKm(double hydrosphereDepthKm) =>
        hydrosphereDepthKm switch
        {
            <= 0.2d => OceanDepthClass.ShallowSea,
            <= 6d => OceanDepthClass.NormalOcean,
            <= 15d => OceanDepthClass.DeepOcean,
            <= 80d => OceanDepthClass.ExtremeOcean,
            <= 150d => OceanDepthClass.UltraDeepOcean,
            <= 500d => OceanDepthClass.WaterworldOcean,
            _ => OceanDepthClass.PressureIceOceanWorld,
        };

    internal static SeafloorBaseType MapSeafloorBaseType(OceanDepthClass depthClass) =>
        depthClass switch
        {
            OceanDepthClass.ShallowSea or OceanDepthClass.NormalOcean => SeafloorBaseType.SedimentCoveredRock,
            OceanDepthClass.DeepOcean or OceanDepthClass.ExtremeOcean => SeafloorBaseType.RockySeafloor,
            OceanDepthClass.UltraDeepOcean or OceanDepthClass.WaterworldOcean => SeafloorBaseType.HighPressureIce,
            _ => SeafloorBaseType.FluidIceMantle,
        };

    private static double DepthClassCap(OceanDepthClass depthClass) =>
        depthClass switch
        {
            OceanDepthClass.ShallowSea => 0.15d,
            OceanDepthClass.NormalOcean => 1.0d,
            OceanDepthClass.DeepOcean => 1.5d,
            OceanDepthClass.ExtremeOcean => 2.5d,
            OceanDepthClass.UltraDeepOcean => 4.0d,
            OceanDepthClass.WaterworldOcean => 8.0d,
            _ => 8.0d,
        };

    private static double Lerp(double min, double max, double t) =>
        min + ((max - min) * Math.Clamp(t, 0d, 1d));
}
