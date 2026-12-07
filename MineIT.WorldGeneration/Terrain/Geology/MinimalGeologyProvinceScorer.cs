using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Geology;

internal static class SpatialResourceNoise
{
    public static double Sample01(int planetSeed, double xMeters, double zMeters, string channel)
    {
        unchecked
        {
            var cellX = (int)Math.Floor(xMeters / 128d);
            var cellZ = (int)Math.Floor(zMeters / 128d);
            var hash = planetSeed;
            hash = (hash * 397) ^ cellX;
            hash = (hash * 397) ^ cellZ;
            // Runtime string hashing is process-randomized; the existing stable
            // seed derivation preserves repeatability in the RDF imported copy.
            hash = MineIT.WorldGeneration.Seeds.SeedDerivation.DeriveSubSeed(hash, channel);
            return (uint)hash / (double)uint.MaxValue;
        }
    }
}

internal static class MinimalGeologyProvinceScorer
{
    private const double SaltRichNoiseThreshold = 0.4d;
    private const double MetalRichScalarThreshold = 0.4d;
    private const double FaultZoneSlopeMin = 0.28d;
    private const double SilicaLatitudeFactorMin = 0.4d;

    public static GeologyProvince Score(MinimalGeologyProvinceRequest request)
    {
        var candidates = new (GeologyProvince Province, double Score)[]
        {
            (GeologyProvince.SedimentaryBasin, ScoreSedimentaryBasin(request)),
            (GeologyProvince.SaltRichProvince, ScoreSaltRichProvince(request)),
            (GeologyProvince.SilicaRichProvince, ScoreSilicaRichProvince(request)),
            (GeologyProvince.MetalRichProvince, ScoreMetalRichProvince(request)),
            (GeologyProvince.FaultZone, ScoreFaultZone(request)),
        };

        var winner = GeologyProvince.None;
        var bestScore = 0d;
        foreach (var (province, score) in candidates)
        {
            if (score <= bestScore)
                continue;

            bestScore = score;
            winner = province;
        }

        return winner;
    }

    private static double ScoreSedimentaryBasin(MinimalGeologyProvinceRequest request)
    {
        if (!request.IsBasin || request.NormalizedElevation > 0.35d)
            return 0d;

        var moistureFactor = request.MoistureBand >= MoistureBand.Moderate ? 0.6d : 0.3d;
        return moistureFactor * (1d - request.NormalizedElevation);
    }

    private static double ScoreSaltRichProvince(MinimalGeologyProvinceRequest request)
    {
        var saltNoise = SpatialResourceNoise.Sample01(
            request.PlanetSeed,
            request.LocalXMeters,
            request.LocalZMeters,
            "salt-richness");
        var basinFactor = request.IsBasin ? 0.5d : 0.2d;
        var brineFactor = request.Hydrosphere is SurfaceHydrosphere.Brine or SurfaceHydrosphere.Saltwater ? 0.4d : 0d;
        var scalarFactor = request.SaltRichness * 0.3d;
        var score = (saltNoise > SaltRichNoiseThreshold ? 0.5d : 0d) + basinFactor + brineFactor + scalarFactor;
        return Math.Clamp(score, 0d, 1d);
    }

    private static double ScoreSilicaRichProvince(MinimalGeologyProvinceRequest request)
    {
        if (request.Biome != SurfaceBiome.Desert || request.Moisture > 0.35d)
            return 0d;

        var latitudeFactor = 1d - Math.Abs(request.LatitudeDegrees) / 90d;
        var dryness = 1d - request.Moisture;
        return Math.Clamp((dryness * latitudeFactor) - SilicaLatitudeFactorMin + 0.4d, 0d, 1d);
    }

    private static double ScoreMetalRichProvince(MinimalGeologyProvinceRequest request)
    {
        if (request.Landform is not (SurfaceLandform.Mountains or SurfaceLandform.Hills))
            return 0d;

        return request.MetalRichness >= MetalRichScalarThreshold
            ? request.MetalRichness
            : 0d;
    }

    private static double ScoreFaultZone(MinimalGeologyProvinceRequest request)
    {
        if (request.SlopeMeters < FaultZoneSlopeMin)
            return 0d;

        if (request.Landform is not (SurfaceLandform.Mountains or SurfaceLandform.Hills))
            return 0d;

        return Math.Clamp(request.SlopeMeters / 0.5d, 0d, 1d);
    }
}

internal readonly record struct MinimalGeologyProvinceRequest(
    int PlanetSeed,
    double LocalXMeters,
    double LocalZMeters,
    double LatitudeDegrees,
    bool IsBasin,
    double NormalizedElevation,
    double Moisture,
    MoistureBand MoistureBand,
    SurfaceBiome Biome,
    SurfaceLandform Landform,
    SurfaceHydrosphere Hydrosphere,
    double SlopeMeters,
    double MetalRichness,
    double SaltRichness);
