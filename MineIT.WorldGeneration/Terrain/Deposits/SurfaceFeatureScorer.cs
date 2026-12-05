using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Geology;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Terrain.Deposits;

public readonly record struct SurfaceFeatureScore(
    SurfaceFeature Feature,
    double Score);

public readonly record struct SurfaceFeatureScoringRequest(
    SurfaceSample Sample,
    CoastalRealm CoastalRealm,
    CoastalBand CoastalBand,
    double EvaporationStrength,
    double VolcanismNorm,
    double SulphurRichness,
    double LatitudeFactor);

internal static class SurfaceFeatureScorer
{
    private const double ScoreThreshold = 0.45d;

    public static SurfaceFeatureScore ScorePrimary(SurfaceFeatureScoringRequest request)
    {
        var candidates = new[]
        {
            ScoreRockExposure(request),
            ScoreExposedSeams(request),
            ScoreDuneSea(request),
            ScorePeatLayer(request),
            ScoreSaltFlat(request),
            ScoreCoast(request),
            ScoreBeach(request),
        };

        var winner = new SurfaceFeatureScore(SurfaceFeature.None, 0d);
        foreach (var candidate in candidates)
        {
            if (candidate.Score > winner.Score)
                winner = candidate;
        }

        return winner.Score >= ScoreThreshold ? winner : new SurfaceFeatureScore(SurfaceFeature.None, 0d);
    }

    private static SurfaceFeatureScore ScoreRockExposure(SurfaceFeatureScoringRequest request)
    {
        var sample = request.Sample;
        if (sample.Landform is not (SurfaceLandform.Mountains or SurfaceLandform.Hills))
            return new SurfaceFeatureScore(SurfaceFeature.RockExposure, 0d);
        if (sample.Slope <= 0.12d)
            return new SurfaceFeatureScore(SurfaceFeature.RockExposure, 0d);

        var barren = sample.Biome is SurfaceBiome.BarrenRock or SurfaceBiome.RockyOutcrop ? 1d : 0d;
        var score = (sample.NormalizedElevation * 0.30d)
            + (sample.Slope * 0.25d)
            + (barren * 0.25d)
            + ((1d - sample.Moisture) * 0.20d);
        return new SurfaceFeatureScore(SurfaceFeature.RockExposure, Math.Clamp(score, 0d, 1d));
    }

    private static SurfaceFeatureScore ScoreExposedSeams(SurfaceFeatureScoringRequest request)
    {
        var sample = request.Sample;
        if (sample.Slope <= 0.22d)
            return new SurfaceFeatureScore(SurfaceFeature.ExposedSeams, 0d);
        if (sample.GeologyProvince is not (GeologyProvince.FaultZone or GeologyProvince.MetalRichProvince))
            return new SurfaceFeatureScore(SurfaceFeature.ExposedSeams, 0d);

        var fault = sample.GeologyProvince == GeologyProvince.FaultZone ? 1d : 0d;
        var metal = sample.GeologyProvince == GeologyProvince.MetalRichProvince ? 1d : 0d;
        var score = (sample.Slope * 0.35d) + (fault * 0.30d) + (metal * 0.20d) + 0.15d;
        return new SurfaceFeatureScore(SurfaceFeature.ExposedSeams, Math.Clamp(score, 0d, 1d));
    }

    private static SurfaceFeatureScore ScoreDuneSea(SurfaceFeatureScoringRequest request)
    {
        var sample = request.Sample;
        if (sample.Biome != SurfaceBiome.Desert || sample.Moisture >= 0.35d)
            return new SurfaceFeatureScore(SurfaceFeature.DuneSea, 0d);

        var silica = sample.GeologyProvince == GeologyProvince.SilicaRichProvince ? 1d : 0d;
        var windProxy = request.LatitudeFactor * (1d - sample.Moisture);
        var score = (windProxy * 0.40d) + 0.25d + ((1d - sample.Moisture) * 0.20d) + (silica * 0.15d);
        return new SurfaceFeatureScore(SurfaceFeature.DuneSea, Math.Clamp(score, 0d, 1d));
    }

    private static SurfaceFeatureScore ScorePeatLayer(SurfaceFeatureScoringRequest request)
    {
        var sample = request.Sample;
        if (sample.Biome != SurfaceBiome.Wetland || sample.Moisture <= 0.55d)
            return new SurfaceFeatureScore(SurfaceFeature.PeatLayer, 0d);

        var sedimentary = sample.GeologyProvince == GeologyProvince.SedimentaryBasin ? 1d : 0d;
        var lowlandProxy = sample.NormalizedElevation < 0.35d ? 1d : 0d;
        var score = 0.40d + (sample.Moisture * 0.35d) + (sedimentary * 0.15d) + (lowlandProxy * 0.10d);
        return new SurfaceFeatureScore(SurfaceFeature.PeatLayer, Math.Clamp(score, 0d, 1d));
    }

    private static SurfaceFeatureScore ScoreSaltFlat(SurfaceFeatureScoringRequest request)
    {
        var sample = request.Sample;
        if (sample.Landform != SurfaceLandform.Basin || request.EvaporationStrength <= 0.50d)
            return new SurfaceFeatureScore(SurfaceFeature.SaltFlat, 0d);

        var brine = sample.Hydrosphere is SurfaceHydrosphere.Brine or SurfaceHydrosphere.Saltwater ? 1d : 0d;
        var score = (request.EvaporationStrength * 0.35d) + 0.25d + 0.20d + (brine * 0.20d);
        return new SurfaceFeatureScore(SurfaceFeature.SaltFlat, Math.Clamp(score, 0d, 1d));
    }

    private static SurfaceFeatureScore ScoreCoast(SurfaceFeatureScoringRequest request)
    {
        var sample = request.Sample;
        if (sample.IsBeachCandidate)
            return new SurfaceFeatureScore(SurfaceFeature.Coast, 0d);

        if (sample.WaterDepthMeters > TerrainTuning.DeepWaterDepthMeters)
            return new SurfaceFeatureScore(SurfaceFeature.Coast, 0d);
        if (sample.Landform is not (SurfaceLandform.Plains or SurfaceLandform.Coast))
            return new SurfaceFeatureScore(SurfaceFeature.Coast, 0d);

        var score = (request.CoastalRealm == CoastalRealm.Coast ? 0.50d : 0d)
            + (request.CoastalBand is CoastalBand.IntertidalZone or CoastalBand.DryBeach ? 0.30d : 0d)
            + (sample.WaterDepthMeters <= TerrainTuning.DeepWaterDepthMeters ? 0.20d : 0d);
        return new SurfaceFeatureScore(SurfaceFeature.Coast, Math.Clamp(score, 0d, 1d));
    }

    private static SurfaceFeatureScore ScoreBeach(SurfaceFeatureScoringRequest request)
    {
        var sample = request.Sample;
        if (!sample.IsBeachCandidate)
            return new SurfaceFeatureScore(SurfaceFeature.Beach, 0d);

        var score = 0.45d
            + (request.CoastalBand == CoastalBand.DryBeach ? 0.30d : 0.15d)
            + ((1d - sample.Slope) * 0.15d)
            + 0.10d;
        return new SurfaceFeatureScore(SurfaceFeature.Beach, Math.Clamp(score, 0d, 1d));
    }
}
