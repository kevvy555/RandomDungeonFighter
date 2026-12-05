namespace MineIT.WorldGeneration.Terrain.Biomes;

/// <summary>
/// Stage 1.6 v2 fixed-reference landform scores. See LandformScoring.md and Stage 1.6 Rules.
/// Slope terms are omitted in calibration preview (neutral 0 contribution).
/// </summary>
internal static class LandformCalibrationScorer
{
    /// <summary>
    /// Relative elevation must reach this multiple of the reference range before mountain elev saturates.
    /// Prevents a hard score ceiling when many cells clamp at NormalizedElevation = 1.
    /// </summary>
    public const double MountainElevationSaturationFactor = 2.0d;

    private static readonly double ReferenceHillReliefMeters =
        (TerrainTuning.RollingHillAmplitudeMeters
         + TerrainTuning.LocalHillAmplitudeMeters
         + (TerrainTuning.HillAmplitudeMeters * 0.35d)) * 0.5d;

    public static double ComputeReferenceRangeMeters(double continentalAmplitudeMeters) =>
        Math.Max(2d * continentalAmplitudeMeters, 1d);

    public static double ComputeRelativeElevation(
        double heightMeters,
        double seaLevelMeters,
        double continentalAmplitudeMeters)
    {
        var referenceRange = ComputeReferenceRangeMeters(continentalAmplitudeMeters);
        return (heightMeters - seaLevelMeters) / referenceRange;
    }

    public static double ComputeNormalizedElevation(
        double heightMeters,
        double seaLevelMeters,
        double continentalAmplitudeMeters) =>
        Saturate(ComputeRelativeElevation(heightMeters, seaLevelMeters, continentalAmplitudeMeters));

    /// <param name="relativeElevation">
    /// Unclamped (height − seaLevel) / referenceRange. Values above 1 continue to rank peaks.
    /// </param>
    public static double ComputeMountainScore(
        double relativeElevation,
        double mountainMask,
        double featureUpliftMask,
        double mountainScoreMin = 0.66d)
    {
        var elevPositive = Math.Max(0d, relativeElevation);
        var elevUnit = Saturate(elevPositive / MountainElevationSaturationFactor);
        var elevTerm = Saturate((elevUnit - mountainScoreMin) / Math.Max(1d - mountainScoreMin, 1e-9));
        var uplift = Saturate(featureUpliftMask);
        var baseRelief = (elevUnit * 0.55d) + (uplift * 0.30d) + (elevTerm * 0.15d);
        var maskModulation = 0.35d + (0.65d * Saturate(mountainMask));
        return Saturate(baseRelief * maskModulation);
    }

    public static double ComputeHillScore(
        double normalizedElevation,
        double mountainMask,
        TerrainNoiseLayerEvaluation evaluation,
        double hillScoreMin = 0.30d)
    {
        var hillStackSignal = ComputeHillStackSignal(evaluation);
        var elevationTerm = Saturate(normalizedElevation / Math.Max(hillScoreMin, 1e-9));
        return Saturate(
            (elevationTerm * 0.35d)
            + ((1d - mountainMask) * 0.20d)
            + (hillStackSignal * 0.15d));
    }

    public static double ComputePlainsScore(
        double normalizedElevation,
        double mountainMask,
        double plainsScoreMax = 0.50d)
    {
        var elevationTerm = 1d - Saturate(normalizedElevation / Math.Max(plainsScoreMax, 1e-9));
        return Saturate((elevationTerm * 0.40d) + ((1d - mountainMask) * 0.25d));
    }

    private static double ComputeHillStackSignal(TerrainNoiseLayerEvaluation evaluation)
    {
        var hillReliefMeters = Math.Abs(evaluation.BroadHillMeters)
            + Math.Abs(evaluation.RollingHillMeters)
            + Math.Abs(evaluation.LocalHillMeters)
            + Math.Abs(evaluation.HillCountryBumpMeters);
        return Saturate(hillReliefMeters / Math.Max(ReferenceHillReliefMeters, 1d));
    }

    private static double Saturate(double value) => Math.Clamp(value, 0d, 1d);
}
