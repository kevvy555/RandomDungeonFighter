using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Features.Shared;

namespace MineIT.WorldGeneration.Terrain.Biomes;

public readonly record struct SurfaceBiomeClassificationRequest(
    PlanetDefinition Planet,
    double ElevationMeters,
    double NormalizedElevation,
    double Slope,
    double WaterDepthMeters,
    bool IsOcean,
    bool IsLake,
    CoastalRealm CoastalRealm,
    bool IsBasin,
    double BasinStrength,
    TemperatureBand TemperatureBand,
    double TemperatureC,
    TemperatureBand RegionalTemperatureBand,
    double RegionalTemperatureC,
    MoistureBand MoistureBand,
    double Moisture,
    double WaterPresence,
    SurfaceLiquidKind LiquidKind,
    SurfaceLiquidPhase LiquidPhase,
    double VolcanicHeat,
    double BiologyPotential,
    double ToxicityPotential,
    double ForestAffinityThreshold,
    double WetlandMoistureThreshold,
    uint MixCellHash = 0)
{
    public static SurfaceBiomeClassificationRequest FromSample(
        PlanetDefinition planet,
        CubeSphereSurfaceAddress address,
        SurfaceSample sample,
        double elevationMeters)
    {
        var isOcean = sample.WaterBodyKind == SurfaceWaterBodyKind.Ocean
            && sample.WaterDepthMeters > TerrainTuning.DeepWaterDepthMeters;
        var isLake = sample.WaterBodyKind == SurfaceWaterBodyKind.Lake
            && sample.WaterDepthMeters > 0d;

        var thresholds = ResolveBiomeGateThresholds(planet);
        var mixCellHash = BiomeMixPicker.ComputeCellHash(planet.PlanetSeed, address);

        return new SurfaceBiomeClassificationRequest(
            planet,
            elevationMeters,
            sample.NormalizedElevation,
            sample.Slope,
            sample.WaterDepthMeters,
            isOcean,
            isLake,
            sample.CoastalRealm,
            sample.IsBasin,
            sample.BasinStrength,
            sample.TemperatureBand,
            sample.TemperatureC,
            sample.RegionalTemperatureBand,
            sample.RegionalTemperatureC,
            sample.MoistureBand,
            sample.Moisture,
            sample.WaterPresence,
            sample.LiquidKind,
            sample.LiquidPhase,
            planet.GenerationProfile.Geology.Volcanism,
            ResolveBiologyPotential(planet),
            planet.GenerationProfile.Chemistry.ToxicityPotential,
            thresholds.ForestAffinityThreshold,
            thresholds.WetlandMoistureThreshold,
            mixCellHash);
    }

    private static (double ForestAffinityThreshold, double WetlandMoistureThreshold) ResolveBiomeGateThresholds(
        PlanetDefinition planet)
    {
        if (planet.CalibratedBiomeThresholds is { } calibrated)
            return (calibrated.ForestAffinityThreshold, calibrated.WetlandMoistureThreshold);

        return (
            ArchetypeBiomeParameters.ResolveForestAffinityThreshold(planet),
            ArchetypeBiomeParameters.ResolveWetlandMoistureThreshold(planet));
    }

    public static double ResolveBiologyPotential(PlanetDefinition planet) =>
        Math.Clamp(planet.ArchetypeAttributes.Biology.PhotosyntheticCoverage, 0d, 1d);
}
