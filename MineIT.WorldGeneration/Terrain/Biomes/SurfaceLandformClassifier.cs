
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Terrain.Biomes;

internal static class SurfaceLandformClassifier
{
    private const double ScoreBlendHalfWidth = TerrainTuning.ScoreBlendHalfWidth;

    public static SurfaceLandform Classify(
        PlanetTerrainProfile profile,
        TerrainNoiseLayerEvaluation evaluation,
        double normalizedElevation,
        double relativeElevation,
        SurfaceWaterClassification water,
        SurfaceLiquidKind liquidKind,
        CoastalRealm coastalRealm,
        bool basinBedSmoothing,
        double featureMountainUpliftMask,
        SurfaceBiomeCalibratedThresholds thresholds,
        bool enableOceanLandform = true)
    {
        if (liquidKind == SurfaceLiquidKind.FrozenWaterIce
            && (basinBedSmoothing || water.WaterBodyKind == SurfaceWaterBodyKind.FrozenBasin))
            return SurfaceLandform.Basin;

        if (water.WaterDepthMeters > 0d && water.WaterBodyKind == SurfaceWaterBodyKind.Lake)
            return SurfaceLandform.Lake;

        if (water.WaterDepthMeters > TerrainTuning.DeepWaterDepthMeters)
        {
            return enableOceanLandform ? SurfaceLandform.Ocean : SurfaceLandform.Coast;
        }

        if (coastalRealm == CoastalRealm.Coast)
            return SurfaceLandform.Coast;

        if (basinBedSmoothing)
            return SurfaceLandform.Basin;

        return ClassifyDryLand(
            profile,
            evaluation,
            normalizedElevation,
            relativeElevation,
            featureMountainUpliftMask,
            thresholds);
    }

    public static SurfaceLandform ClassifyDryLand(
        PlanetTerrainProfile profile,
        TerrainNoiseLayerEvaluation evaluation,
        double normalizedElevation,
        double relativeElevation,
        double featureMountainUpliftMask,
        SurfaceBiomeCalibratedThresholds thresholds)
    {
        var mountainScore = ComputeMountainScore(profile, evaluation, relativeElevation, featureMountainUpliftMask);
        if (mountainScore >= thresholds.MountainScoreThreshold)
            return SurfaceLandform.Mountains;

        var plainsScore = ComputePlainsScore(normalizedElevation, evaluation.MountainMask);
        if (plainsScore >= thresholds.PlainsScoreThreshold)
            return SurfaceLandform.Plains;

        var hillScore = ComputeHillScore(normalizedElevation, evaluation, featureMountainUpliftMask);
        if (hillScore >= thresholds.HillsScoreThreshold)
            return SurfaceLandform.Hills;

        return SurfaceLandform.Plains;
    }

    public static SurfaceLandformBlendWeights ComputeBlendWeights(
        PlanetTerrainProfile profile,
        TerrainNoiseLayerEvaluation evaluation,
        SurfaceBiomeCalibratedThresholds thresholds,
        double normalizedElevation,
        double relativeElevation,
        double featureMountainUpliftMask,
        double waterDepth,
        CoastalRealm coastalRealm,
        bool lakeBedSmoothing)
    {
        if (waterDepth > 0d && coastalRealm != CoastalRealm.Coast)
        {
            // Submerged lake/ocean beds use the water landform weight channel.
            return new SurfaceLandformBlendWeights(0d, 0d, 0d, 0d, 1d);
        }

        var coastWeight = coastalRealm == CoastalRealm.Coast ? 1d : 0d;
        var basinWeight = lakeBedSmoothing ? 1d : 0d;

        var mountainScore = ComputeMountainScore(profile, evaluation, relativeElevation, featureMountainUpliftMask);
        var hillScore = ComputeHillScore(normalizedElevation, evaluation, featureMountainUpliftMask);
        var plainsScore = ComputePlainsScore(normalizedElevation, evaluation.MountainMask);

        var mountainWeight = Smoothstep(
            thresholds.MountainScoreThreshold - ScoreBlendHalfWidth,
            thresholds.MountainScoreThreshold + ScoreBlendHalfWidth,
            mountainScore);
        var plainsBias = Smoothstep(
            thresholds.PlainsScoreThreshold - ScoreBlendHalfWidth,
            thresholds.PlainsScoreThreshold + ScoreBlendHalfWidth,
            plainsScore);
        var hillWeight = Smoothstep(
            thresholds.HillsScoreThreshold - ScoreBlendHalfWidth,
            thresholds.HillsScoreThreshold + ScoreBlendHalfWidth,
            hillScore) * (1d - mountainWeight) * (1d - (plainsBias * 0.85d));
        var plainsWeight = Math.Max(0d, 1d - mountainWeight - hillWeight);
        plainsWeight = Math.Max(plainsWeight, plainsBias * (1d - mountainWeight));

        return new SurfaceLandformBlendWeights(
            plainsWeight,
            hillWeight,
            mountainWeight,
            coastWeight,
            basinWeight).Normalized();
    }

    internal static double ComputeMountainScore(
        PlanetTerrainProfile profile,
        TerrainNoiseLayerEvaluation evaluation,
        double relativeElevation,
        double featureMountainUpliftMask)
    {
        return LandformCalibrationScorer.ComputeMountainScore(
            relativeElevation,
            evaluation.MountainMask,
            featureMountainUpliftMask,
            profile.MountainBiomeScoreThreshold);
    }

    internal static double ComputeHillScore(
        double normalizedElevation,
        TerrainNoiseLayerEvaluation evaluation,
        double featureMountainUpliftMask)
    {
        return LandformCalibrationScorer.ComputeHillScore(
            normalizedElevation,
            evaluation.MountainMask,
            evaluation,
            hillScoreMin: 0.30d);
    }

    internal static double ComputePlainsScore(double normalizedElevation, double mountainMask) =>
        LandformCalibrationScorer.ComputePlainsScore(normalizedElevation, mountainMask);

    private static double Smoothstep(double edge0, double edge1, double value)
    {
        var t = Saturate((value - edge0) / Math.Max(edge1 - edge0, 1e-9));
        return t * t * (3d - (2d * t));
    }

    private static double Saturate(double value) => Math.Clamp(value, 0d, 1d);
}
