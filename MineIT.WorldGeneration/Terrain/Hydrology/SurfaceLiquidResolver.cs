using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Terrain.Hydrology;

public static class SurfaceLiquidResolver
{
    private const float MethaneCarbonThreshold = 0.60f;
    private const float VolcanicLavaHeatThreshold = 0.62f;
    private const float VolcanicAcidSulphurThreshold = 0.55f;

    public static SurfaceLiquidKind Resolve(
        PlanetDefinition planet,
        SurfaceWaterClassification water,
        BasinFeature? dominantBasin,
        double temperatureC,
        TemperatureBand temperatureBand)
    {
        if (water.WaterDepthMeters <= 0d)
            return ResolveSolidBasinLiquid(planet, water, dominantBasin);

        return ResolveStandingLiquid(planet, water, dominantBasin, temperatureC);
    }

    public static bool IsRenderableLiquid(SurfaceLiquidKind liquidKind) =>
        liquidKind is SurfaceLiquidKind.FreshWater
            or SurfaceLiquidKind.Methane
            or SurfaceLiquidKind.Lava
            or SurfaceLiquidKind.Acid
            or SurfaceLiquidKind.ToxicChemical;

    public static SurfaceLiquidPhase ResolvePhase(
        SurfaceLiquidKind liquidKind,
        double temperatureC,
        TemperatureBand temperatureBand)
    {
        return liquidKind switch
        {
            SurfaceLiquidKind.None => SurfaceLiquidPhase.None,
            SurfaceLiquidKind.FrozenWaterIce => SurfaceLiquidPhase.FrozenSolid,
            SurfaceLiquidKind.Lava => SurfaceLiquidPhase.Molten,
            SurfaceLiquidKind.FreshWater or SurfaceLiquidKind.Methane or SurfaceLiquidKind.Acid or SurfaceLiquidKind.ToxicChemical =>
                temperatureBand == TemperatureBand.Molten || temperatureC > 200d
                    ? SurfaceLiquidPhase.Vapor
                    : SurfaceLiquidPhase.Liquid,
            _ => SurfaceLiquidPhase.None,
        };
    }

    private static SurfaceLiquidKind ResolveStandingLiquid(
        PlanetDefinition planet,
        SurfaceWaterClassification water,
        BasinFeature? dominantBasin,
        double temperatureC)
    {
        return PlanetTypeGameplayMapping.ResolveBranch(planet.PlanetType) switch
        {
            PlanetGameplayBranch.Cryogenic => ResolveCryogenicStandingLiquid(planet, dominantBasin),
            PlanetGameplayBranch.VolcanicRocky => ResolveVolcanicStandingLiquid(planet, dominantBasin),
            PlanetGameplayBranch.Water or PlanetGameplayBranch.HabitableTemperate =>
                water.WaterBodyKind is SurfaceWaterBodyKind.Lake or SurfaceWaterBodyKind.Ocean
                    ? ResolveTemperateStandingLiquid(temperatureC)
                    : SurfaceLiquidKind.None,
            _ => SurfaceLiquidKind.None,
        };
    }

    private static SurfaceLiquidKind ResolveTemperateStandingLiquid(double temperatureC) =>
        temperatureC < 0d
            ? SurfaceLiquidKind.FrozenWaterIce
            : SurfaceLiquidKind.FreshWater;

    private static SurfaceLiquidKind ResolveSolidBasinLiquid(
        PlanetDefinition planet,
        SurfaceWaterClassification water,
        BasinFeature? dominantBasin)
    {
        if (!PlanetTypeGameplayMapping.IsCryogenicBranch(planet.PlanetType))
            return SurfaceLiquidKind.None;

        if (water.WaterBodyKind != SurfaceWaterBodyKind.FrozenBasin || dominantBasin is null)
            return SurfaceLiquidKind.None;

        return ResolveCryogenicBasinLiquid(planet, dominantBasin) == SurfaceLiquidKind.Methane
            ? SurfaceLiquidKind.None
            : SurfaceLiquidKind.FrozenWaterIce;
    }

    private static SurfaceLiquidKind ResolveCryogenicStandingLiquid(
        PlanetDefinition planet,
        BasinFeature? dominantBasin)
    {
        if (dominantBasin is null)
            return SurfaceLiquidKind.None;

        return ResolveCryogenicBasinLiquid(planet, dominantBasin);
    }

    private static SurfaceLiquidKind ResolveCryogenicBasinLiquid(PlanetDefinition planet, BasinFeature basin)
    {
        var regionalCarbon = ComputeRegionalCarbonRichness(planet, basin);
        return regionalCarbon >= MethaneCarbonThreshold
            ? SurfaceLiquidKind.Methane
            : SurfaceLiquidKind.FrozenWaterIce;
    }

    private static SurfaceLiquidKind ResolveVolcanicStandingLiquid(
        PlanetDefinition planet,
        BasinFeature? dominantBasin)
    {
        if (dominantBasin is null || dominantBasin.Kind != BasinFeatureKind.Volcanic)
            return SurfaceLiquidKind.None;

        var geology = planet.GenerationProfile.Geology;
        var chemistry = planet.GenerationProfile.Chemistry;
        var heatScore = ComputeVolcanicHeatScore(geology, chemistry, dominantBasin.Seed);

        if (heatScore >= VolcanicLavaHeatThreshold)
            return SurfaceLiquidKind.Lava;

        if (chemistry.SulphurRichness >= VolcanicAcidSulphurThreshold)
            return SurfaceLiquidKind.Acid;

        return SurfaceLiquidKind.ToxicChemical;
    }

    internal static float ComputeRegionalCarbonRichness(PlanetDefinition planet, BasinFeature basin)
    {
        var seedOffset = (GetSeedUnit(basin.Seed) - 0.5f) * 0.40f;
        return Math.Clamp(planet.GenerationProfile.Chemistry.CarbonRichness + seedOffset, 0f, 1f);
    }

    internal static double ComputeVolcanicHeatScore(
        PlanetGeologyProfile geology,
        PlanetChemistryProfile chemistry,
        int basinSeed)
    {
        var seedJitter = (GetSeedUnit(basinSeed) - 0.5f) * 0.30f;
        return Math.Clamp(
            (geology.Volcanism * 0.55f)
            + (chemistry.ChemicalReactivity * 0.25f)
            + (chemistry.ToxicityPotential * 0.10f)
            + seedJitter,
            0f,
            1f);
    }

    private static float GetSeedUnit(int seed)
    {
        unchecked
        {
            var hash = (seed * 1664525) + 1013904223;
            return (uint)hash / (float)uint.MaxValue;
        }
    }
}
