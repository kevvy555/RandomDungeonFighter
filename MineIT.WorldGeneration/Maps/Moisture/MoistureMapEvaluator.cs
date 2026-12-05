
using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Maps.Moisture;

public sealed class MoistureMapEvaluator
{
    private const double FrozenMoistureCap = 0.35;
    private const double StandingLiquidMoistureFloor = 0.9;
    private const double ProceduralBasinMaskWeight = 0.5;

    public MoistureEvaluation Evaluate(MoistureSampleRequest request)
    {
        var profile = request.Profile;
        var moistureProfile = profile.Moisture;

        var effectiveBasinStrength = Math.Max(
            request.DominantBasinStrength,
            request.BasinMask * ProceduralBasinMaskWeight);
        var basinContribution = effectiveBasinStrength * moistureProfile.BasinFillScale;

        var temperaturePenalty = ComputeTemperaturePenalty(request);

        var waterBodyContribution = 0d;
        var moisture = request.MacroMoisture01 + basinContribution - temperaturePenalty;

        var waterPresence =
            request.MacroMoisture01 * moistureProfile.WaterPresence
            + basinContribution;

        var iceCoverage = (double)moistureProfile.IcePotential;

        ApplyWaterBodyAndLiquidRules(
            request,
            ref moisture,
            ref waterPresence,
            ref waterBodyContribution,
            ref iceCoverage);

        moisture = Math.Clamp(moisture, 0d, 1d);
        waterPresence = Math.Clamp(waterPresence, 0d, 1d);
        iceCoverage = Math.Clamp(iceCoverage, 0d, 1d);

        var band = MoistureBandClassifier.Classify(moisture);

        return new MoistureEvaluation(
            moisture,
            waterPresence,
            band,
            request.MacroMoisture01,
            waterBodyContribution,
            basinContribution,
            RainfallContribution: request.Rainfall01,
            EvaporationPenalty: request.Evaporation01,
            temperaturePenalty,
            iceCoverage);
    }

    private static double ComputeTemperaturePenalty(MoistureSampleRequest request)
    {
        if (request.TemperatureC <= 80d)
            return 0d;

        var hasStandingLiquidWater =
            request.LiquidKind == SurfaceLiquidKind.FreshWater
            && request.WaterBodyKind is SurfaceWaterBodyKind.Ocean or SurfaceWaterBodyKind.Lake;

        if (hasStandingLiquidWater)
            return 0d;

        return InverseLerp(80d, 150d, request.TemperatureC) * 0.5;
    }

    private static void ApplyWaterBodyAndLiquidRules(
        MoistureSampleRequest request,
        ref double moisture,
        ref double waterPresence,
        ref double waterBodyContribution,
        ref double iceCoverage)
    {
        var hasWaterBody = request.WaterBodyKind != SurfaceWaterBodyKind.None;
        var hasLiquid = request.LiquidKind != SurfaceLiquidKind.None;
        var isFrozen =
            request.LiquidKind == SurfaceLiquidKind.FrozenWaterIce
            || TemperatureBandClassifier.IsFrozenBand(request.TemperatureBand);

        if (hasWaterBody || hasLiquid)
        {
            waterBodyContribution = Math.Max(waterPresence, 1d) - waterPresence;
            waterPresence = 1d;
        }

        if (isFrozen)
        {
            moisture = Math.Min(moisture, FrozenMoistureCap);
            iceCoverage = Math.Max(iceCoverage, 0.75);
        }
        else if (request.LiquidKind == SurfaceLiquidKind.FreshWater
            && request.WaterBodyKind is SurfaceWaterBodyKind.Ocean or SurfaceWaterBodyKind.Lake)
        {
            var moistureBoost = Math.Max(0d, StandingLiquidMoistureFloor - moisture);
            waterBodyContribution += moistureBoost;
            moisture = Math.Max(moisture, StandingLiquidMoistureFloor);
        }
        else if (request.LiquidKind == SurfaceLiquidKind.Methane)
        {
            moisture = Math.Min(moisture, 0.25);
            waterPresence = Math.Max(waterPresence, 0.6);
        }
        else if (request.LiquidKind is SurfaceLiquidKind.Lava
            or SurfaceLiquidKind.Acid
            or SurfaceLiquidKind.ToxicChemical)
        {
            moisture = Math.Min(moisture, 0.15);
        }
        else if (request.WaterBodyKind == SurfaceWaterBodyKind.DryBasin)
        {
            moisture = Math.Min(moisture, 0.25);
        }
    }

    private static double InverseLerp(double min, double max, double value)
    {
        if (max <= min)
            return 0d;

        return Math.Clamp((value - min) / (max - min), 0d, 1d);
    }
}
