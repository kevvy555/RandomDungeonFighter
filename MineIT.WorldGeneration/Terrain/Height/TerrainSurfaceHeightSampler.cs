
namespace MineIT.WorldGeneration.Terrain.Height;

internal enum TerrainHeightSampleMode
{
    PreFeature,
    LandSurface,
    Full,
}

internal static class TerrainSurfaceHeightSampler
{
    internal static double Sample(
        PlanetDefinition planet,
        SurfaceFeatureLocalCoordinates local,
        IMountainRangeFeatureProvider? mountainRanges,
        IBasinFeatureProvider? basins,
        TerrainHeightSampleMode mode,
        long? excludeMountainFeatureId = null)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        var evaluation = TerrainHeightEvaluation.EvaluateNoiseLayers(planet, unitDirection);
        var height = evaluation.HeightMeters;

        if (mode == TerrainHeightSampleMode.PreFeature)
        {
            if (mountainRanges is null)
                return height;

            height += TerrainHeightEvaluation.EvaluateFeatureMountainContribution(
                planet,
                mountainRanges,
                new SurfaceSampleRequest(planet.PlanetId, address),
                unitDirection,
                local,
                excludeMountainFeatureId).Meters;
            return height;
        }

        var basinContribution = basins is null
            ? default(BasinHeightContributionResult)
            : BasinHeightContribution.Evaluate(basins.GetNearbyBasins(new SurfaceSampleRequest(planet.PlanetId, address)), local);
        BasinHeightContribution.ApplyToHeight(ref height, basinContribution, evaluation.BasinMeters);

        if (mountainRanges is not null)
        {
            height += TerrainHeightEvaluation.EvaluateFeatureMountainContribution(
                planet,
                mountainRanges,
                new SurfaceSampleRequest(planet.PlanetId, address),
                unitDirection,
                local,
                excludeMountainFeatureId).Meters;
        }

        if (mode == TerrainHeightSampleMode.Full)
        {
            var profile = planet.Terrain.Profile;
            var seaLevel = profile.SeaLevelMeters;
            var macroShelfHeight = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, unitDirection);
            var flags = planet.ResolvedFeatureFlags;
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

            if (TerrainHeightEvaluation.IsOpenOceanCandidate(macroShelfHeight, seaLevel, basinContribution))
            {
                var subSeaDepth = seaLevel - height;
                height -= TerrainHeightEvaluation.EvaluateOceanBathymetryMeters(
                    planet,
                    unitDirection,
                    subSeaDepth,
                    macroShelfHeight,
                    seaLevel);
            }
        }

        return height;
    }

    internal static double EstimateLandSurfaceSlope(
        PlanetDefinition planet,
        Vector3D unitDirection,
        IMountainRangeFeatureProvider mountainRanges,
        IBasinFeatureProvider basins,
        double sampleSpacingMeters)
    {
        var origin = CubeSphereProjection.FromUnitSphere(unitDirection);
        var originLocal = SurfaceFeatureLocalCoordinatesConverter.FromAddress(origin, planet.RadiusMeters);

        var leftLocal = OffsetLocal(originLocal, -sampleSpacingMeters, 0d);
        var rightLocal = OffsetLocal(originLocal, sampleSpacingMeters, 0d);
        var downLocal = OffsetLocal(originLocal, 0d, -sampleSpacingMeters);
        var upLocal = OffsetLocal(originLocal, 0d, sampleSpacingMeters);

        var left = Sample(planet, leftLocal, mountainRanges, basins, TerrainHeightSampleMode.LandSurface);
        var right = Sample(planet, rightLocal, mountainRanges, basins, TerrainHeightSampleMode.LandSurface);
        var down = Sample(planet, downLocal, mountainRanges, basins, TerrainHeightSampleMode.LandSurface);
        var up = Sample(planet, upLocal, mountainRanges, basins, TerrainHeightSampleMode.LandSurface);

        return Math.Sqrt(
            Math.Pow((right - left) / (2d * sampleSpacingMeters), 2d)
            + Math.Pow((up - down) / (2d * sampleSpacingMeters), 2d));
    }

    private static SurfaceFeatureLocalCoordinates OffsetLocal(
        SurfaceFeatureLocalCoordinates local,
        double eastMeters,
        double northMeters) =>
        new(local.Face, local.LocalXMeters + eastMeters, local.LocalZMeters + northMeters);
}
