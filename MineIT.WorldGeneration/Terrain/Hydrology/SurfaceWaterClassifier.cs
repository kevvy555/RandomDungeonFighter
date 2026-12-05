
namespace MineIT.WorldGeneration.Terrain.Hydrology;

public readonly record struct SurfaceWaterClassification(
    double WaterLevelMeters,
    double WaterDepthMeters,
    SurfaceWaterBodyKind WaterBodyKind,
    bool IsBelowSeaLevel,
    SurfaceWaterBodyId WaterBodyId = default);

internal static class SurfaceWaterClassifier
{
    private const double LiquidStabilityLakeThreshold = 0.5f;
    private const double VolcanicLiquidFillThreshold = 0.35d;
    private const double MaxFillAboveSeaLevelMeters = 24d;
    private const double SeedJitterRangeMeters = 8d;
    private const double LagoonMaxDepthMeters = 50d;
    private static bool IsEligibleForLakeFill(PlanetDefinition planet, BasinFeature basin, double fillLevelMeters)
    {
        return LakeFillEligibilityCache.GetOrAdd(
            (planet.PlanetId, basin.FeatureId),
            _ =>
            {
                var mountainRanges = new DeterministicMountainRangeFeatureProvider(planet);
                var resolvedFill = ResolveBasinFillLevel(
                    planet,
                    basin,
                    planet.Terrain.Profile.SeaLevelMeters,
                    useIcePotential: false);
                return BasinPlacementSuitability.IsEligibleLowlandLakeBasin(
                    planet,
                    mountainRanges,
                    basin,
                    resolvedFill);
            });
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string PlanetId, long FeatureId), bool> LakeFillEligibilityCache = new();

    public static SurfaceWaterClassification Classify(
        PlanetDefinition planet,
        double heightMeters,
        double macroShelfHeightMeters,
        BasinHeightContributionResult basinContribution)
    {
        var seaLevel = planet.Terrain.Profile.SeaLevelMeters;

        if (basinContribution.InDepression && basinContribution.DominantBasin is { } dominantBasin)
            return ClassifyBasinFill(
                planet,
                heightMeters,
                macroShelfHeightMeters,
                seaLevel,
                dominantBasin,
                basinContribution);

        var isBelowSeaLevel = macroShelfHeightMeters < seaLevel;
        if (isBelowSeaLevel && OpenOceanSupportEvaluator.SupportsOpenOcean(planet))
        {
            var oceanDepth = Math.Max(0d, seaLevel - heightMeters);
            return new SurfaceWaterClassification(
                seaLevel,
                oceanDepth,
                SurfaceWaterBodyKind.Ocean,
                true);
        }

        return new SurfaceWaterClassification(
            seaLevel,
            0d,
            SurfaceWaterBodyKind.None,
            isBelowSeaLevel);
    }

    private static SurfaceWaterClassification ClassifyBasinFill(
        PlanetDefinition planet,
        double heightMeters,
        double macroShelfHeightMeters,
        double seaLevel,
        BasinFeature dominantBasin,
        BasinHeightContributionResult basinContribution)
    {
        return dominantBasin.Kind switch
        {
            BasinFeatureKind.Volcanic => ClassifyVolcanicBasin(
                planet,
                heightMeters,
                macroShelfHeightMeters,
                seaLevel,
                dominantBasin,
                basinContribution),
            BasinFeatureKind.Cryogenic => ClassifyFilledBasin(
                planet,
                heightMeters,
                macroShelfHeightMeters,
                seaLevel,
                dominantBasin,
                basinContribution,
                SurfaceWaterBodyKind.FrozenBasin,
                useIcePotential: true),
            _ => ClassifyTemperateBasin(
                planet,
                heightMeters,
                macroShelfHeightMeters,
                seaLevel,
                dominantBasin,
                basinContribution),
        };
    }

    private static SurfaceWaterClassification ClassifyVolcanicBasin(
        PlanetDefinition planet,
        double heightMeters,
        double macroShelfHeightMeters,
        double seaLevel,
        BasinFeature dominantBasin,
        BasinHeightContributionResult basinContribution)
    {
        if (ComputeVolcanicLiquidFactor(planet) < VolcanicLiquidFillThreshold)
        {
            return new SurfaceWaterClassification(
                seaLevel,
                0d,
                SurfaceWaterBodyKind.DryBasin,
                heightMeters < seaLevel);
        }

        return ClassifyFilledBasin(
            planet,
            heightMeters,
            macroShelfHeightMeters,
            seaLevel,
            dominantBasin,
            basinContribution,
            SurfaceWaterBodyKind.Lake,
            useIcePotential: false,
            useVolcanicLiquid: true);
    }

    private static SurfaceWaterClassification ClassifyTemperateBasin(
        PlanetDefinition planet,
        double heightMeters,
        double macroShelfHeightMeters,
        double seaLevel,
        BasinFeature dominantBasin,
        BasinHeightContributionResult basinContribution)
    {
        var moisture = planet.GenerationProfile.Moisture;
        if (moisture.LiquidStability < LiquidStabilityLakeThreshold)
        {
            return new SurfaceWaterClassification(
                seaLevel,
                0d,
                SurfaceWaterBodyKind.DryBasin,
                heightMeters < seaLevel);
        }

        return ClassifyFilledBasin(
            planet,
            heightMeters,
            macroShelfHeightMeters,
            seaLevel,
            dominantBasin,
            basinContribution,
            SurfaceWaterBodyKind.Lake,
            useIcePotential: false);
    }

    private static SurfaceWaterClassification ClassifyFilledBasin(
        PlanetDefinition planet,
        double heightMeters,
        double macroShelfHeightMeters,
        double seaLevel,
        BasinFeature dominantBasin,
        BasinHeightContributionResult basinContribution,
        SurfaceWaterBodyKind waterBodyKind,
        bool useIcePotential,
        bool useVolcanicLiquid = false)
    {
        var fillLevel = ResolveBasinFillLevel(planet, dominantBasin, seaLevel, useIcePotential, useVolcanicLiquid);
        if (waterBodyKind == SurfaceWaterBodyKind.Lake
            && dominantBasin.Kind != BasinFeatureKind.Volcanic
            && !IsEligibleForLakeFill(planet, dominantBasin, fillLevel))
        {
            return new SurfaceWaterClassification(
                seaLevel,
                0d,
                SurfaceWaterBodyKind.DryBasin,
                heightMeters < seaLevel);
        }

        if (basinContribution.InDepression && heightMeters < seaLevel)
        {
            var connectedToOpenOcean = BasinOpenOceanConnectivityResolver.IsConnectedToOpenOcean(
                planet,
                dominantBasin,
                seaLevel);
            if (connectedToOpenOcean && planet.ResolvedFeatureFlags.EnableOceanBasinConnectivity && OpenOceanSupportEvaluator.SupportsOpenOcean(planet))
            {
                var oceanDepth = Math.Max(0d, seaLevel - heightMeters);
                return new SurfaceWaterClassification(
                    seaLevel,
                    oceanDepth,
                    SurfaceWaterBodyKind.Ocean,
                    true);
            }

            if (BasinOpenOceanConnectivityResolver.IsBasinEnclosed(planet, dominantBasin, seaLevel))
            {
                var nearCoast = Math.Abs(macroShelfHeightMeters - seaLevel) <= TerrainTuning.ShoreCoastBandMeters;
                var lagoonDepth = seaLevel - fillLevel;
                if (nearCoast && lagoonDepth >= 0d && lagoonDepth < LagoonMaxDepthMeters)
                {
                    var lagoonDepthMeters = Math.Max(0d, fillLevel - heightMeters);
                    return new SurfaceWaterClassification(
                        fillLevel,
                        lagoonDepthMeters,
                        SurfaceWaterBodyKind.Lake,
                        true,
                        ResolveDiscreteBodyId(planet, dominantBasin, lagoonDepthMeters));
                }
            }
        }

        var waterDepth = Math.Max(0d, fillLevel - heightMeters);

        return new SurfaceWaterClassification(
            fillLevel,
            waterDepth,
            waterBodyKind,
            heightMeters < seaLevel,
            ResolveDiscreteBodyId(planet, dominantBasin, waterDepth));
    }

    private static SurfaceWaterBodyId ResolveDiscreteBodyId(
        PlanetDefinition planet,
        BasinFeature basin,
        double waterDepthMeters) =>
        waterDepthMeters > 0d
            ? SurfaceWaterBodyId.FromFeatureBasin(
                planet.PlanetId,
                planet.GenerationVersion,
                basin.Face,
                basin.FeatureId)
            : SurfaceWaterBodyId.None;

    internal static double ResolveBasinFillLevel(
        PlanetDefinition planet,
        BasinFeature basin,
        double seaLevel,
        bool useIcePotential,
        bool useVolcanicLiquid = false)
    {
        var moisture = planet.GenerationProfile.Moisture;
        var moistureFactor = useVolcanicLiquid
            ? ComputeVolcanicLiquidFactor(planet)
            : useIcePotential
                ? ComputeIceMoistureFactor(moisture)
                : ComputeLiquidMoistureFactor(moisture);

        var seedJitter = (GetSeedUnit(basin.Seed) * 2d - 1d) * SeedJitterRangeMeters;
        var fillOffset = Lerp(-basin.MaxDepthMeters * 0.4d, MaxFillAboveSeaLevelMeters, moistureFactor) + seedJitter;
        return seaLevel + fillOffset;
    }

    internal static double ComputeLiquidMoistureFactor(MoistureGenerationProfile moisture) =>
        Math.Clamp(
            (moisture.WaterPresence * 0.35d)
            + (moisture.MoistureLevel * 0.35d)
            + (moisture.LiquidStability * 0.30d),
            0d,
            1d);

    internal static double ComputeIceMoistureFactor(MoistureGenerationProfile moisture) =>
        Math.Clamp(
            (moisture.WaterPresence * 0.30d)
            + (moisture.IcePotential * 0.45d)
            + (moisture.MoistureLevel * 0.25d),
            0d,
            1d);

    internal static double ComputeVolcanicLiquidFactor(PlanetDefinition planet)
    {
        var geology = planet.GenerationProfile.Geology;
        var chemistry = planet.GenerationProfile.Chemistry;
        return Math.Clamp(
            (geology.Volcanism * 0.50d)
            + (chemistry.SulphurRichness * 0.30d)
            + (chemistry.ChemicalReactivity * 0.20d),
            0d,
            1d);
    }

    private static double GetSeedUnit(int seed)
    {
        unchecked
        {
            var hash = (seed * 1664525) + 1013904223;
            return (uint)hash / (double)uint.MaxValue;
        }
    }

    private static double Lerp(double min, double max, double t) => min + ((max - min) * t);
}
