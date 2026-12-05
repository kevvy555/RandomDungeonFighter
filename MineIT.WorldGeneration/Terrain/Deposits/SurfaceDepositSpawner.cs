using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Geology;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Terrain.Deposits;

public enum P0SurfaceFindSite
{
    SurfaceRockFields,
    SurfaceMudFlats,
    Forests,
    SurfaceOutcrops,
    ExposedCliffFaces,
    SurfaceLakes,
    SurfaceSandDunes,
    SaltwaterSurfaceBodies,
    PeatLikeSurfaceBogs,
    DryMineralBeds,
}

public readonly record struct SurfaceFindSiteMatch(
    P0SurfaceFindSite FindSite,
    double SiteSuitability);

internal static class P0SurfaceFindSiteEvaluator
{
    public static IReadOnlyList<SurfaceFindSiteMatch> Evaluate(
        PlanetDefinition planet,
        SurfaceSample sample,
        SurfaceFeature primaryFeature,
        double latitudeFactor)
    {
        var matches = new List<SurfaceFindSiteMatch>();
        TryAdd(matches, P0SurfaceFindSite.SurfaceRockFields, MatchesSurfaceRockFields(sample));
        TryAdd(matches, P0SurfaceFindSite.SurfaceMudFlats, MatchesSurfaceMudFlats(sample));
        TryAdd(matches, P0SurfaceFindSite.Forests, MatchesForests(sample));
        TryAdd(matches, P0SurfaceFindSite.SurfaceOutcrops, MatchesSurfaceOutcrops(sample, primaryFeature));
        TryAdd(matches, P0SurfaceFindSite.ExposedCliffFaces, MatchesExposedCliffFaces(sample, primaryFeature));
        TryAdd(matches, P0SurfaceFindSite.SurfaceLakes, MatchesSurfaceLakes(sample));
        TryAdd(matches, P0SurfaceFindSite.SurfaceSandDunes, MatchesSurfaceSandDunes(sample, latitudeFactor));
        TryAdd(matches, P0SurfaceFindSite.SaltwaterSurfaceBodies, MatchesSaltwaterSurfaceBodies(planet, sample));
        TryAdd(matches, P0SurfaceFindSite.PeatLikeSurfaceBogs, MatchesPeatLikeSurfaceBogs(sample, primaryFeature));
        TryAdd(matches, P0SurfaceFindSite.DryMineralBeds, MatchesDryMineralBeds(sample, primaryFeature, planet));
        return matches;
    }

    private static void TryAdd(List<SurfaceFindSiteMatch> matches, P0SurfaceFindSite site, double suitability)
    {
        if (suitability > 0d)
            matches.Add(new SurfaceFindSiteMatch(site, suitability));
    }

    private static double MatchesSurfaceRockFields(SurfaceSample sample) =>
        sample.Landform == SurfaceLandform.Plains
        && sample.Biome == SurfaceBiome.Grassland
        && sample.Slope < 0.15d
        && sample.WaterDepthMeters <= TerrainTuning.DeepWaterDepthMeters
            ? 1d
            : 0d;

    private static double MatchesSurfaceMudFlats(SurfaceSample sample) =>
        sample.Biome == SurfaceBiome.Wetland
        && sample.NormalizedElevation < 0.35d
        && sample.Moisture > 0.55d
        && sample.Slope < 0.08d
            ? 1d
            : 0d;

    private static double MatchesForests(SurfaceSample sample) =>
        sample.Biome == SurfaceBiome.Forest
        && sample.WaterDepthMeters <= TerrainTuning.DeepWaterDepthMeters
        && sample.Moisture > 0.4d
            ? 1d
            : 0d;

    private static double MatchesSurfaceOutcrops(SurfaceSample sample, SurfaceFeature feature) =>
        sample.Landform is SurfaceLandform.Mountains or SurfaceLandform.Hills
        && feature == SurfaceFeature.RockExposure
        && sample.Slope > 0.12d
            ? 1d
            : 0d;

    private static double MatchesExposedCliffFaces(SurfaceSample sample, SurfaceFeature feature) =>
        sample.Slope > 0.28d
        && feature == SurfaceFeature.ExposedSeams
            ? 1d
            : 0d;

    private static double MatchesSurfaceLakes(SurfaceSample sample) =>
        sample.WaterDepthMeters > TerrainTuning.DeepWaterDepthMeters
        && sample.Landform is SurfaceLandform.Lake or SurfaceLandform.Basin
            ? 1d
            : 0d;

    private static double MatchesSurfaceSandDunes(SurfaceSample sample, double latitudeFactor) =>
        sample.Biome == SurfaceBiome.Desert
        && ((1d - sample.Moisture) * latitudeFactor) > 0.45d
            ? 1d
            : 0d;

    private static double MatchesSaltwaterSurfaceBodies(PlanetDefinition planet, SurfaceSample sample)
    {
        if (sample.WaterBodyKind == SurfaceWaterBodyKind.Ocean && sample.WaterDepthMeters > 50d)
            return 1d;

        if (sample.Landform == SurfaceLandform.Basin
            && sample.Hydrosphere is SurfaceHydrosphere.Brine or SurfaceHydrosphere.Saltwater)
        {
            var saltNoise = SpatialResourceNoise.Sample01(
                planet.PlanetSeed,
                sample.HeightMeters,
                sample.WaterLevelMeters,
                "salt-richness");
            if (saltNoise > 0.4d)
                return 1d;
        }

        return 0d;
    }

    private static double MatchesPeatLikeSurfaceBogs(SurfaceSample sample, SurfaceFeature feature) =>
        sample.Biome == SurfaceBiome.Wetland
        && feature == SurfaceFeature.PeatLayer
        && sample.Moisture > 0.6d
            ? 1d
            : 0d;

    private static double MatchesDryMineralBeds(
        SurfaceSample sample,
        SurfaceFeature feature,
        PlanetDefinition planet)
    {
        if (sample.Biome == SurfaceBiome.Desert && sample.Moisture < 0.25d)
            return 1d;

        if (feature == SurfaceFeature.DuneSea)
            return 1d;

        return planet.GenerationProfile.Moisture.EvaporationStrength > 0.55d
            && sample.Biome == SurfaceBiome.Desert
            ? 0.8d
            : 0d;
    }
}

public readonly record struct SurfaceDepositSpawnResult(
    P0SurfaceFindSite FindSite,
    bool Spawned,
    double SpawnRoll,
    double SpawnThreshold);

public static class SurfaceDepositSpawner
{
    private static readonly Dictionary<P0SurfaceFindSite, double> RowRarity = new()
    {
        [P0SurfaceFindSite.SurfaceRockFields] = 0.015d,
        [P0SurfaceFindSite.SurfaceMudFlats] = 0.012d,
        [P0SurfaceFindSite.Forests] = 0.020d,
        [P0SurfaceFindSite.SurfaceOutcrops] = 0.010d,
        [P0SurfaceFindSite.ExposedCliffFaces] = 0.008d,
        [P0SurfaceFindSite.SurfaceLakes] = 0.018d,
        [P0SurfaceFindSite.SurfaceSandDunes] = 0.014d,
        [P0SurfaceFindSite.SaltwaterSurfaceBodies] = 0.016d,
        [P0SurfaceFindSite.PeatLikeSurfaceBogs] = 0.011d,
        [P0SurfaceFindSite.DryMineralBeds] = 0.013d,
    };

    public static IReadOnlyList<SurfaceDepositSpawnResult> TrySpawnP0(
        PlanetDefinition planet,
        CubeSphereSurfaceAddress address,
        SurfaceSample sample,
        SurfaceFeature primaryFeature,
        double shorelineProximity)
    {
        var latitudeDegrees = Math.Asin(Math.Clamp(CubeSphereProjection.ToUnitSphere(address).Y, -1d, 1d)) * (180d / Math.PI);
        var latitudeFactor = 1d - (Math.Abs(latitudeDegrees) / 90d);
        var matches = P0SurfaceFindSiteEvaluator.Evaluate(planet, sample, primaryFeature, latitudeFactor);
        var depositSeed = SeedDerivation.DeriveSubSeed(planet.PlanetSeed, $"deposit-{address.FaceId}-{address.U:F4}-{address.V:F4}");
        var results = new List<SurfaceDepositSpawnResult>(matches.Count);

        foreach (var match in matches)
        {
            var rowRarity = RowRarity[match.FindSite];
            var threshold = rowRarity * match.SiteSuitability;
            var roll = DeterministicRng.HashToUnitInterval(
                SeedDerivation.DeriveSubSeed(depositSeed, match.FindSite.ToString()));
            results.Add(new SurfaceDepositSpawnResult(match.FindSite, roll < threshold, roll, threshold));
        }

        return results;
    }

    public static SurfaceFeatureScoringRequest BuildScoringRequest(
        PlanetDefinition planet,
        SurfaceSample sample,
        CubeSphereSurfaceAddress address)
    {
        var latitudeDegrees = Math.Asin(Math.Clamp(CubeSphereProjection.ToUnitSphere(address).Y, -1d, 1d)) * (180d / Math.PI);
        return new SurfaceFeatureScoringRequest(
            sample,
            sample.CoastalRealm,
            sample.CoastalBand,
            planet.GenerationProfile.Moisture.EvaporationStrength,
            planet.GenerationProfile.Geology.Volcanism,
            planet.GenerationProfile.Chemistry.SulphurRichness,
            1d - (Math.Abs(latitudeDegrees) / 90d));
    }
}
