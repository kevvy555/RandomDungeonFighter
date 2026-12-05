using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Terrain.Biomes;

public static class SurfaceClimateBiomeAffinityEvaluator
{
    private const double BlendHalfWidth = TerrainTuning.ScoreBlendHalfWidth;
    private const double LowSlopeThreshold = 0.12d;
    private const double MediumSlopeThreshold = 0.35d;
    private const double HighVolcanicHeatThreshold = 0.55d;
    private const double LowWaterPresenceThreshold = 0.25d;
    private const double MediumWaterPresenceThreshold = 0.45d;
    private const double HighWaterPresenceThreshold = 0.60d;
    private const double HighBiologyThreshold = 0.50d;
    private const double HighToxicityThreshold = 0.55d;
    private const double GrasslandBiologyThreshold = 0.20d;
    private const double ColdPlainsSnowTemperatureC = -8d;
    private const double ForestSnowTemperatureBlendWidthC = 22d;

    public static SurfaceClimateBiomeAffinities Evaluate(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        SurfaceLandformBlendWeights landformBlendWeights)
    {
        if (IsWaterLandform(landform))
            return SurfaceClimateBiomeAffinities.None;

        return new SurfaceClimateBiomeAffinities(
            BarrenRock: EvaluateBarrenRock(request),
            Forest: EvaluateForest(request, landform),
            Wetland: EvaluateWetland(request),
            Desert: EvaluateDesert(request),
            IceField: EvaluateIceField(request, landform),
            CryogenicField: EvaluateCryogenicField(request, landform),
            VolcanicRock: EvaluateVolcanicRock(request),
            LavaPlain: EvaluateLavaPlain(request),
            AshPlain: EvaluateAshPlain(request, landform),
            SnowPlain: EvaluateSnowPlain(request, landform, landformBlendWeights),
            Tundra: EvaluateTundra(request, landform),
            Grassland: EvaluateGrassland(request, landform),
            RockyOutcrop: EvaluateRockyOutcrop(request, landform),
            ToxicWasteland: EvaluateToxicWasteland(request, landform),
            Beach: 0d);
    }

    private static double EvaluateForest(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        var temperatureScore = SmoothTemperatureSupport(
            request.TemperatureC,
            minC: -32d,
            peakMinC: -5d,
            peakMaxC: 35d,
            maxC: 48d);
        var moistureScore = request.MoistureBand switch
        {
            MoistureBand.Moderate => Smoothstep(0.30d, 0.50d, request.Moisture),
            MoistureBand.Wet => Smoothstep(0.55d, 0.75d, request.Moisture),
            MoistureBand.Saturated => Smoothstep(LowSlopeThreshold, MediumSlopeThreshold, request.Slope),
            _ => Smoothstep(0.18d, 0.34d, request.Moisture) * 0.35d,
        };
        var slopeScore = 1d - Smoothstep(MediumSlopeThreshold - BlendHalfWidth, MediumSlopeThreshold + BlendHalfWidth, request.Slope);
        var biologyScore = Smoothstep(
            HighBiologyThreshold - BlendHalfWidth,
            HighBiologyThreshold + BlendHalfWidth,
            request.BiologyPotential);
        var coldPlainsSnowOverlap = landform == SurfaceLandform.Plains
            ? Smoothstep(
                ColdPlainsSnowTemperatureC - ForestSnowTemperatureBlendWidthC,
                ColdPlainsSnowTemperatureC + (ForestSnowTemperatureBlendWidthC * 0.35d),
                request.TemperatureC)
            * Smoothstep(
                HighWaterPresenceThreshold - 0.14d,
                HighWaterPresenceThreshold + 0.14d,
                request.WaterPresence)
            : 0d;

        return Saturate(
            temperatureScore
            * moistureScore
            * slopeScore
            * biologyScore
            * (1d - (coldPlainsSnowOverlap * 0.90d)));
    }

    private static double EvaluateGrassland(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        if (landform != SurfaceLandform.Plains)
            return 0d;

        var temperatureCategory = TemperatureBandMapper.ToGameplayCategory(request.TemperatureBand);

        var temperatureScore = TemperatureBandMapper.SupportsGrassland(temperatureCategory) ? 1d : 0d;
        var moistureScore = request.MoistureBand is MoistureBand.Moderate or MoistureBand.Dry or MoistureBand.Wet
            ? 1d - Smoothstep(0.78d, 0.92d, request.Moisture)
            : 0d;
        var slopeScore = 1d - Smoothstep(LowSlopeThreshold, LowSlopeThreshold + BlendHalfWidth, request.Slope);
        var biologyScore = Smoothstep(
            GrasslandBiologyThreshold - BlendHalfWidth,
            HighBiologyThreshold - BlendHalfWidth,
            request.BiologyPotential);
        var forestOverlap = Smoothstep(
            HighBiologyThreshold - BlendHalfWidth,
            HighBiologyThreshold + BlendHalfWidth,
            request.BiologyPotential)
            * (request.MoistureBand is MoistureBand.Moderate or MoistureBand.Wet ? 1d : 0d);

        return Saturate(temperatureScore * moistureScore * slopeScore * biologyScore * (1d - forestOverlap));
    }

    private static double EvaluateTundra(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        var temperatureScore = TemperatureBandMapper.ToGameplayCategory(request.TemperatureBand) == TemperatureGameplayCategory.Cold ? 1d : 0d;
        var moistureScore = request.MoistureBand is MoistureBand.Moderate or MoistureBand.Wet
            ? Smoothstep(0.35d, 0.65d, request.Moisture)
            : 0d;
        var slopeScore = 1d - Smoothstep(MediumSlopeThreshold - BlendHalfWidth, MediumSlopeThreshold + BlendHalfWidth, request.Slope);
        var snowOverlap = landform == SurfaceLandform.Plains
            ? Smoothstep(
                HighWaterPresenceThreshold - 0.12d,
                HighWaterPresenceThreshold + 0.12d,
                request.WaterPresence)
            : 0d;

        return Saturate(temperatureScore * moistureScore * slopeScore * (1d - snowOverlap));
    }

    private static double EvaluateRockyOutcrop(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        var landformScore = landform is SurfaceLandform.Mountains or SurfaceLandform.Hills ? 1d : 0.35d;
        var slopeScore = Smoothstep(MediumSlopeThreshold - BlendHalfWidth, MediumSlopeThreshold + BlendHalfWidth, request.Slope);
        var dryScore = 1d - Smoothstep(0.72d, 0.90d, request.Moisture);
        var volcanicPenalty = Smoothstep(
            HighVolcanicHeatThreshold - BlendHalfWidth,
            HighVolcanicHeatThreshold + BlendHalfWidth,
            request.VolcanicHeat);

        return Saturate(landformScore * Math.Max(slopeScore, landformScore * 0.5d) * dryScore * (1d - volcanicPenalty));
    }

    private static double EvaluateSnowPlain(
        SurfaceBiomeClassificationRequest request,
        SurfaceLandform landform,
        SurfaceLandformBlendWeights landformBlendWeights)
    {
        var plainsScore = landform == SurfaceLandform.Plains
            ? 1d
            : Saturate(landformBlendWeights.Plains);
        var temperatureScore = 1d - Smoothstep(
            ColdPlainsSnowTemperatureC - ForestSnowTemperatureBlendWidthC,
            ColdPlainsSnowTemperatureC + ForestSnowTemperatureBlendWidthC,
            request.TemperatureC);
        var waterScore = Smoothstep(
            HighWaterPresenceThreshold - 0.12d,
            HighWaterPresenceThreshold + 0.12d,
            request.WaterPresence);

        return Saturate(plainsScore * temperatureScore * waterScore);
    }

    private static double EvaluateWetland(SurfaceBiomeClassificationRequest request)
    {
        var temperatureScore = TemperatureBandMapper.SupportsWetland(TemperatureBandMapper.ToGameplayCategory(request.TemperatureBand)) ? 1d : 0.35d;
        var slopeScore = 1d - Smoothstep(LowSlopeThreshold, LowSlopeThreshold + BlendHalfWidth, request.Slope);
        var saturatedScore = request.MoistureBand == MoistureBand.Saturated
            ? Smoothstep(0.78d, 0.92d, request.Moisture)
            : 0d;
        var wetScore = request.MoistureBand == MoistureBand.Wet
            ? Smoothstep(MediumWaterPresenceThreshold - BlendHalfWidth, MediumWaterPresenceThreshold + BlendHalfWidth, request.WaterPresence)
            : 0d;

        return Saturate(temperatureScore * slopeScore * Math.Max(saturatedScore, wetScore));
    }

    private static double EvaluateDesert(SurfaceBiomeClassificationRequest request)
    {
        var temperatureScore = SmoothTemperatureSupport(request.TemperatureC, 35d, 55d, 95d, 130d);
        var moistureScore = request.MoistureBand is MoistureBand.Arid or MoistureBand.Dry
            ? 1d - Smoothstep(0.22d, 0.42d, request.Moisture)
            : 0d;

        return Saturate(temperatureScore * moistureScore);
    }

    private static double EvaluateIceField(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        var temperatureScore = TemperatureBandMapper.IsIceFieldBand(request.TemperatureBand) ? 1d : 0d;
        var waterScore = Smoothstep(
            MediumWaterPresenceThreshold - BlendHalfWidth,
            MediumWaterPresenceThreshold + BlendHalfWidth,
            request.WaterPresence);
        var landformScore = landform is SurfaceLandform.Plains or SurfaceLandform.Hills or SurfaceLandform.Basin or SurfaceLandform.Lake
            ? 1d
            : 0.35d;

        return Saturate(temperatureScore * waterScore * landformScore);
    }

    private static double EvaluateCryogenicField(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        var temperatureScore = request.TemperatureBand == TemperatureBand.Cryogenic ? 1d : 0d;
        var basinScore = landform == SurfaceLandform.Basin || request.IsBasin ? 1d : 0.25d;
        var waterScore = Smoothstep(
            MediumWaterPresenceThreshold - BlendHalfWidth,
            MediumWaterPresenceThreshold + BlendHalfWidth,
            request.WaterPresence);

        return Saturate(temperatureScore * basinScore * waterScore);
    }

    private static double EvaluateVolcanicRock(SurfaceBiomeClassificationRequest request)
    {
        var temperatureScore = TemperatureBandMapper.IsVolcanicHeatBand(request.TemperatureBand) ? 1d : 0d;
        var volcanicScore = Smoothstep(
            HighVolcanicHeatThreshold - BlendHalfWidth,
            HighVolcanicHeatThreshold + BlendHalfWidth,
            request.VolcanicHeat);
        var dryScore = 1d - Smoothstep(
            LowWaterPresenceThreshold - BlendHalfWidth,
            LowWaterPresenceThreshold + BlendHalfWidth,
            request.WaterPresence);

        return Saturate(temperatureScore * volcanicScore * dryScore);
    }

    private static double EvaluateLavaPlain(SurfaceBiomeClassificationRequest request)
    {
        if (request.LiquidPhase == SurfaceLiquidPhase.Molten || request.LiquidKind == SurfaceLiquidKind.Lava)
            return 1d;

        return 0d;
    }

    private static double EvaluateAshPlain(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        if (!PlanetTypeGameplayMapping.IsVolcanicBranch(request.Planet.PlanetType) || landform != SurfaceLandform.Plains)
            return 0d;

        var volcanicScore = Smoothstep(0.28d, 0.42d, request.VolcanicHeat);
        var dryScore = 1d - Smoothstep(
            LowWaterPresenceThreshold - BlendHalfWidth,
            LowWaterPresenceThreshold + BlendHalfWidth,
            request.WaterPresence);

        return Saturate(volcanicScore * dryScore);
    }

    private static double EvaluateBarrenRock(SurfaceBiomeClassificationRequest request)
    {
        var wetPenalty = request.MoistureBand is MoistureBand.Wet or MoistureBand.Saturated ? 1d : 0d;
        var biologyPenalty = request.BiologyPotential >= HighBiologyThreshold
            && request.MoistureBand == MoistureBand.Moderate
            && TemperatureBandMapper.SupportsForest(TemperatureBandMapper.ToGameplayCategory(request.TemperatureBand))
            ? 1d
            : 0d;

        return Saturate(1d - Math.Max(wetPenalty, biologyPenalty * 0.85d));
    }

    private static double EvaluateToxicWasteland(SurfaceBiomeClassificationRequest request, SurfaceLandform landform)
    {
        if (IsWaterLandform(landform))
            return 0d;

        var toxicityScore = Smoothstep(
            HighToxicityThreshold - BlendHalfWidth,
            HighToxicityThreshold + BlendHalfWidth,
            request.ToxicityPotential);
        var biologyPenalty = 1d - Smoothstep(
            GrasslandBiologyThreshold,
            HighBiologyThreshold,
            request.BiologyPotential);
        var wetPenalty = request.MoistureBand is MoistureBand.Wet or MoistureBand.Saturated ? 1d : 0d;

        return Saturate(toxicityScore * biologyPenalty * (1d - wetPenalty));
    }

    private static bool IsWaterLandform(SurfaceLandform landform) =>
        landform is SurfaceLandform.Ocean or SurfaceLandform.Lake or SurfaceLandform.Coast;

    private static double SmoothTemperatureSupport(
        double temperatureC,
        double minC,
        double peakMinC,
        double peakMaxC,
        double maxC)
    {
        var rising = Smoothstep(minC, peakMinC, temperatureC);
        var falling = 1d - Smoothstep(peakMaxC, maxC, temperatureC);
        return Saturate(rising * falling);
    }

    private static double Smoothstep(double edge0, double edge1, double value)
    {
        var t = Saturate((value - edge0) / Math.Max(edge1 - edge0, 1e-9));
        return t * t * (3d - (2d * t));
    }

    private static double Saturate(double value) => Math.Clamp(value, 0d, 1d);
}
