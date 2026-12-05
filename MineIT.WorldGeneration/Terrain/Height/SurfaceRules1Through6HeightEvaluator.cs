using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Height;

/// <summary>
/// Shared Rules 1–6 height evaluation for Stage 1.5b, Stage 1.6 calibration, and runtime sampling.
/// Excludes Rule 7 bathymetry. Matches runtime dry-land height order including rift and coastal carves.
/// </summary>
internal static class SurfaceRules1Through6HeightEvaluator
{
    public static double Evaluate(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog,
        CubeSphereSurfaceAddress address) =>
        EvaluateSample(planet, catalog, address).HeightMeters;

    public static Rules1Through6Sample EvaluateSample(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog,
        CubeSphereSurfaceAddress address)
    {
        var flags = planet.ResolvedFeatureFlags;
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);
        var request = new SurfaceSampleRequest(planet.PlanetId, address);

        var macroShelfHeight = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, unitDirection);
        var evaluation = TerrainHeightEvaluation.EvaluateNoiseLayers(planet, unitDirection);
        var featureMountains = flags.EnableElevationPlacedMountains
            ? TerrainHeightEvaluation.EvaluateFeatureMountainContribution(
                planet,
                catalog.Mountains,
                request,
                unitDirection,
                local)
            : FeatureMountainContribution.None;

        var profile = planet.Terrain.Profile;
        var height = flags.EnableElevationPlacedMountains
            ? ApplyProceduralMountainSuppression(
                evaluation,
                featureMountains.UpliftMask,
                profile.MountainRangeFrequency,
                planet)
            : evaluation.HeightMeters;

        var basinContribution = flags.EnableElevationPlacedBasins
            ? BasinHeightContribution.Evaluate(catalog.Basins.GetNearbyBasins(request), local)
            : default;

        if (flags.EnableElevationPlacedBasins)
            height = ApplyBasinToHeight(height, basinContribution, evaluation.BasinMeters);

        if (flags.EnableElevationPlacedMountains)
        {
            var riftContribution = RiftValleyHeightContribution.Evaluate(
                planet,
                catalog.Rifts,
                request,
                unitDirection);
            height -= riftContribution.DepressionMeters;
            height += featureMountains.Meters;
        }

        var seaLevel = profile.SeaLevelMeters;
        if (flags.EnableOceanOpenWater && flags.EnableHeightContinentalMacro)
        {
            height -= CoastalMarginEvaluation.EvaluateTalusCarveMeters(
                planet,
                unitDirection,
                macroShelfHeight,
                height,
                seaLevel,
                basinContribution);
            height -= CoastalMarginEvaluation.EvaluateBeachRampCarveMeters(
                planet,
                unitDirection,
                macroShelfHeight,
                height,
                seaLevel,
                basinContribution);
        }

        return new Rules1Through6Sample(
            height,
            macroShelfHeight,
            evaluation,
            featureMountains,
            basinContribution);
    }

    internal static double ApplyProceduralMountainSuppression(
        TerrainNoiseLayerEvaluation evaluation,
        double featureMountainUpliftMask,
        double mountainRangeFrequency,
        PlanetDefinition planet)
    {
        if (planet.TectonicLayout.PlateCount >= 2)
            return evaluation.HeightMeters - evaluation.NoiseMountainMeters;

        const double proceduralMountainRetention = 0.795d;
        var height = evaluation.HeightMeters - (evaluation.NoiseMountainMeters * (1d - proceduralMountainRetention));
        if (featureMountainUpliftMask > 0.05d)
        {
            height -= evaluation.NoiseMountainMeters
                * proceduralMountainRetention
                * Math.Min(1d, featureMountainUpliftMask * 1.2d);
        }

        return height;
    }

    internal static double ResolveProceduralMountainRetention(double mountainRangeFrequency, PlanetDefinition planet)
    {
        if (planet.TectonicLayout.PlateCount >= 2)
            return 0d;

        return 0.795d;
    }

    private static double ApplyBasinToHeight(
        double height,
        BasinHeightContributionResult basinContribution,
        double proceduralBasinMeters)
    {
        BasinHeightContribution.ApplyToHeight(ref height, basinContribution, proceduralBasinMeters);
        return height;
    }
}

internal readonly record struct Rules1Through6Sample(
    double HeightMeters,
    double MacroShelfHeightMeters,
    TerrainNoiseLayerEvaluation Evaluation,
    FeatureMountainContribution FeatureMountains,
    BasinHeightContributionResult BasinContribution);
