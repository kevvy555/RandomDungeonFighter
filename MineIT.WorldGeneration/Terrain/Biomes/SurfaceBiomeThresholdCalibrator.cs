
using MineIT.WorldGeneration.Maps.Coastal;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Biomes;

internal readonly record struct SurfaceBiomeScoreSample(
    double MountainScore,
    double HillScore,
    double PlainsScore);

public readonly record struct SurfaceBiomeCalibratedThresholds(
    double MountainScoreThreshold,
    double HillsScoreThreshold,
    double PlainsScoreThreshold,
    double ForestAffinityThreshold,
    double WetlandMoistureThreshold)
{
    public static SurfaceBiomeCalibratedThresholds FromProfileDefaults(PlanetTerrainProfile profile) =>
        new(
            profile.MountainBiomeScoreThreshold,
            profile.HillsBiomeScoreThreshold,
            0.50d,
            0.50d,
            0.60d);
}

internal static class SurfaceBiomeThresholdCalibrator
{
    private const int MinDryLandSamples = 500;
    private const double DefaultPlainsScoreThreshold = 0.50d;

    public static SurfaceBiomeCalibratedThresholds Calibrate(PlanetDefinition planet) =>
        Calibrate(planet, ElevationFeatureCatalogBuilder.Build(planet));

    public static SurfaceBiomeCalibratedThresholds Calibrate(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var biomeGates = new SurfaceBiomeCalibratedThresholds(
            0d,
            0d,
            0d,
            ArchetypeBiomeParameters.ResolveForestAffinityThreshold(planet),
            ArchetypeBiomeParameters.ResolveWetlandMoistureThreshold(planet));

        var samples = CollectDryLandScoreSamples(planet, catalog);
        if (samples.Count < MinDryLandSamples)
        {
            var defaults = SurfaceBiomeCalibratedThresholds.FromProfileDefaults(planet.Terrain.Profile);
            return defaults with
            {
                ForestAffinityThreshold = biomeGates.ForestAffinityThreshold,
                WetlandMoistureThreshold = biomeGates.WetlandMoistureThreshold,
            };
        }

        var mountainLandFraction = MountainRangeArchetypeParameters.ResolveMountainLandFraction(planet);
        var targetPlainsFraction = ArchetypeBiomeParameters.ResolveTargetPlainsLandFraction(planet);
        var hillsOfRemainingFraction = ArchetypeBiomeParameters.ResolveHillsOfRemainingLandFraction(planet);

        var sortedByMountain = samples.OrderByDescending(sample => sample.MountainScore).ToList();
        var mountainCount = Math.Clamp((int)Math.Round(sortedByMountain.Count * mountainLandFraction), 1, sortedByMountain.Count);
        var mountainScores = sortedByMountain.Select(sample => sample.MountainScore).ToList();
        var mountainThreshold = LandformPercentileThreshold.Resolve(mountainScores, mountainCount);

        var nonMountain = sortedByMountain
            .Where(sample => sample.MountainScore < mountainThreshold)
            .OrderByDescending(sample => sample.PlainsScore)
            .ToList();
        if (nonMountain.Count == 0)
            nonMountain = sortedByMountain.Skip(mountainCount).OrderByDescending(sample => sample.PlainsScore).ToList();

        var nonMountainFraction = Math.Max(1d - mountainLandFraction, 0.01d);
        var plainsOfNonMountain = targetPlainsFraction / nonMountainFraction;
        var plainsCount = Math.Clamp((int)Math.Round(nonMountain.Count * plainsOfNonMountain), 1, nonMountain.Count);
        var plainsScores = nonMountain.Select(sample => sample.PlainsScore).ToList();
        var plainsThreshold = LandformPercentileThreshold.Resolve(plainsScores, plainsCount);

        var hillCandidates = nonMountain
            .Where(sample => sample.PlainsScore < plainsThreshold)
            .OrderByDescending(sample => sample.HillScore)
            .ToList();
        if (hillCandidates.Count == 0)
            hillCandidates = nonMountain.OrderByDescending(sample => sample.HillScore).ToList();

        var hillsCount = Math.Clamp((int)Math.Round(hillCandidates.Count * hillsOfRemainingFraction), 1, hillCandidates.Count);
        var hillsScores = hillCandidates.Select(sample => sample.HillScore).ToList();
        var hillsThreshold = LandformPercentileThreshold.Resolve(hillsScores, hillsCount);

        return new SurfaceBiomeCalibratedThresholds(
            mountainThreshold,
            hillsThreshold,
            plainsThreshold,
            biomeGates.ForestAffinityThreshold,
            biomeGates.WetlandMoistureThreshold);
    }

    private static List<SurfaceBiomeScoreSample> CollectDryLandScoreSamples(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog)
    {
        var samples = new List<SurfaceBiomeScoreSample>();
        var profile = planet.Terrain.Profile;

        foreach (CubeSphereFaceId face in Enum.GetValues<CubeSphereFaceId>())
        {
            for (var u = -0.8d; u <= 0.8d; u += 0.08d)
            {
                for (var v = -0.8d; v <= 0.8d; v += 0.08d)
                {
                    if (!TrySampleDryLandScores(planet, catalog, face, u, v, out var scoreSample))
                        continue;

                    samples.Add(scoreSample);
                }
            }
        }

        return samples;
    }

    private static bool TrySampleDryLandScores(
        PlanetDefinition planet,
        IElevationFeatureCatalog catalog,
        CubeSphereFaceId face,
        double u,
        double v,
        out SurfaceBiomeScoreSample scoreSample)
    {
        scoreSample = default;
        var address = new CubeSphereSurfaceAddress(face, u, v, 0d);
        var sample = SurfaceRules1Through6HeightEvaluator.EvaluateSample(planet, catalog, address);
        var water = SurfaceWaterClassifier.Classify(
            planet,
            sample.HeightMeters,
            sample.MacroShelfHeightMeters,
            sample.BasinContribution);
        if (water.WaterDepthMeters > 0.5d
            || new CoastalMapEvaluator().Evaluate(new CoastalMapSampleRequest(
                sample.HeightMeters,
                planet.Terrain.Profile.SeaLevelMeters,
                sample.MacroShelfHeightMeters,
                water.WaterDepthMeters,
                water.WaterBodyKind,
                planet.ResolvedFeatureFlags.EnableOceanOpenWater,
                sample.BasinContribution.InDepression,
                sample.BasinContribution.InRim && !sample.BasinContribution.InDepression)).Realm == CoastalRealm.Coast
            || sample.BasinContribution.BasinBedSmoothing)
            return false;

        var relativeElevation = LandformCalibrationScorer.ComputeRelativeElevation(
            sample.HeightMeters,
            planet.Terrain.Profile.SeaLevelMeters,
            planet.Terrain.Profile.ContinentalAmplitudeMeters);
        var normalizedElevation = Math.Clamp(relativeElevation, 0d, 1d);

        scoreSample = new SurfaceBiomeScoreSample(
            LandformCalibrationScorer.ComputeMountainScore(
                relativeElevation,
                sample.Evaluation.MountainMask,
                sample.FeatureMountains.UpliftMask),
            LandformCalibrationScorer.ComputeHillScore(
                normalizedElevation,
                sample.Evaluation.MountainMask,
                sample.Evaluation),
            LandformCalibrationScorer.ComputePlainsScore(
                normalizedElevation,
                sample.Evaluation.MountainMask));
        return true;
    }
}
