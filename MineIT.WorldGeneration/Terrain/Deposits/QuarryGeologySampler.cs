using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Terrain.Geology;

namespace MineIT.WorldGeneration.Terrain.Deposits;

/// <summary>Provisional D18 engineering calibration; independent of rendering and visitation order.</summary>
public sealed record QuarryGeologyProfile
{
    public double ShallowProbability { get; init; } = 0.35;
    public double MinRadiusMeters { get; init; } = 20;
    public double MaxRadiusMeters { get; init; } = 85;
    public double MinShallowThicknessMeters { get; init; } = 2;
    public double MaxShallowThicknessMeters { get; init; } = 20;
    public double RecoverableFraction { get; init; } = 0.10;
    public double SurfaceEquivalentThicknessMeters { get; init; } = 1;
    public double PartialExposureProbability { get; init; } = .35;
    public double MajorExposureProbability { get; init; } = .10;
}

public sealed record QuarryGeologicalBody(
    string OccurrenceId, string CategoryId, CubeSphereSurfaceAddress Center,
    double RadiusMeters, double TopDepthMeters, double BottomDepthMeters, double RecoverableVolumeM3,
    GeologyProvince Province)
{
    // Extraction depths remain nonnegative. Geometry can cross the terrain datum.
    public double? GeometryTopDepthMeters { get; init; }
    public double SignedTopDepthMeters => GeometryTopDepthMeters ?? TopDepthMeters;
    public double ThicknessMeters => BottomDepthMeters - SignedTopDepthMeters;
    public bool IsShallow => BottomDepthMeters > 0d && TopDepthMeters > 0d;
}

/// <summary>Queries one canonical LOD0 kilometre cell. In-situ bodies are distinct from
/// the existing loose-rock/vegetation harvest objects. Physical geometry uses the same body ID.</summary>
public static class QuarryGeologySampler
{
    public const double CellSizeMeters = 1000;
    public const double MaximumDepthMeters = 50;

    public static IReadOnlyList<QuarryGeologicalBody> Query(PlanetDefinition planet,
        IPlanetSurfaceSampler sampler, CubeSphereSurfaceAddress address, QuarryGeologyProfile? profile = null)
    {
        profile ??= new();
        Validate(profile);
        var addressing = new CubeSphereChunkAddressing(planet.RadiusMeters, CellSizeMeters);
        var cell = addressing.ToChunkCoordinate(address);
        var center = addressing.GetChunkCenterAddress(cell);
        var sample = sampler.Sample(new SurfaceSampleRequest(planet.PlanetId, center, IncludeSlope: true));
        if (sample.WaterDepthMeters > 0 || sample.IsBelowSeaLevel) return [];

        var key = FormattableString.Invariant($"quarry-v1:{planet.PlanetId}:{cell.FaceId}:{cell.X}:{cell.Y}");
        var seed = SeedDerivation.DeriveSubSeed(planet.PlanetSeed, key);
        var result = new List<QuarryGeologicalBody>(2);
        var surfaceFeature = SurfaceFeatureScorer.ScorePrimary(
            SurfaceDepositSpawner.BuildScoringRequest(planet, sample, center)).Feature;
        var surface = SurfaceDepositSpawner.TrySpawnP0(planet, center, sample, surfaceFeature, 0)
            .Where(s => s.Spawned).Select(s => SurfaceCategory(s.FindSite))
            .FirstOrDefault(category => category is not null);
        if (surface is not null)
        {
            var radius = Roll(seed, "surface-radius", profile.MinRadiusMeters, profile.MaxRadiusMeters);
            result.Add(new QuarryGeologicalBody(key + ":surface", surface, center, radius, 0, 0,
                Math.PI * radius * radius * profile.SurfaceEquivalentThicknessMeters * profile.RecoverableFraction,
                sample.GeologyProvince));
        }

        if (Roll(seed, "shallow-exists", 0, 1) < profile.ShallowProbability)
        {
            var category = ShallowCategory(sample.GeologyProvince, seed);
            if (category is not null)
            {
                var radius = Roll(seed, "shallow-radius", profile.MinRadiusMeters, profile.MaxRadiusMeters);
                var thickness = Roll(seed, "shallow-thickness", profile.MinShallowThicknessMeters, profile.MaxShallowThicknessMeters);
                var top = Roll(seed, "shallow-top", 0.01, MaximumDepthMeters - thickness);
                var signedTop = ResolveShallowTop(seed, top, thickness, profile);
                var bottom = signedTop + thickness;
                var volume = 4d / 3d * Math.PI * radius * radius * thickness / 2;
                result.Add(new QuarryGeologicalBody(key + ":shallow", category, center, radius,
                    Math.Max(.01d, signedTop), bottom, volume * profile.RecoverableFraction, sample.GeologyProvince)
                {
                    GeometryTopDepthMeters = signedTop,
                });
            }
        }
        return result;
    }

    /// <summary>Move the same ellipsoid vertically without changing its dimensions,
    /// category, identity or recoverable volume. Less than half its height is exposed
    /// at the centre, so the major part of the body remains underground.</summary>
    public static double ResolveShallowTop(int seed, double buriedTop, double thickness,
        QuarryGeologyProfile profile)
    {
        var roll = Roll(seed, "shallow-exposure", 0, 1);
        if (roll < profile.MajorExposureProbability)
            return -thickness * Roll(seed, "major-exposure-height", .30d, .45d);
        if (roll < profile.MajorExposureProbability + profile.PartialExposureProbability)
            return -thickness * Roll(seed, "partial-exposure-height", .08d, .25d);
        return buriedTop;
    }

    public static double? TopElevationAt(QuarryGeologicalBody body, double centreHeight,
        double horizontalDistanceMeters)
    {
        if (!body.IsShallow || horizontalDistanceMeters < 0d ||
            horizontalDistanceMeters > body.RadiusMeters) return null;
        var t = horizontalDistanceMeters / body.RadiusMeters;
        var half = body.ThicknessMeters / 2d;
        return centreHeight - body.SignedTopDepthMeters - half
            + half * Math.Sqrt(Math.Max(0d, 1d - t * t));
    }

    private static double Roll(int seed, string salt, double min, double max)
        => DeterministicRng.Uniform(min, max, SeedDerivation.DeriveSubSeed(seed, salt));

    private static string? SurfaceCategory(P0SurfaceFindSite site) => site switch
    {
        P0SurfaceFindSite.SurfaceRockFields or P0SurfaceFindSite.SurfaceOutcrops
            or P0SurfaceFindSite.ExposedCliffFaces => "stone-aggregate",
        P0SurfaceFindSite.SurfaceMudFlats => "clay-mineral",
        P0SurfaceFindSite.SurfaceSandDunes or P0SurfaceFindSite.DryMineralBeds => "silica-mineral",
        _ => null,
    };

    private static string? ShallowCategory(GeologyProvince province, int seed) => province switch
    {
        GeologyProvince.SedimentaryBasin or GeologyProvince.OldSeabed or GeologyProvince.CarbonBasin
            => Roll(seed, "category", 0, 1) < 0.5 ? "clay-mineral" : "stone-aggregate",
        GeologyProvince.SilicaRichProvince => "silica-mineral",
        GeologyProvince.HydrothermalProvince or GeologyProvince.SulphurRichProvince
            or GeologyProvince.ToxicChemicalProvince => null,
        _ => "stone-aggregate",
    };

    private static void Validate(QuarryGeologyProfile p)
    {
        if (!double.IsFinite(p.ShallowProbability) || p.ShallowProbability < 0 || p.ShallowProbability > 1
            || !double.IsFinite(p.MinRadiusMeters) || !double.IsFinite(p.MaxRadiusMeters)
            || p.MinRadiusMeters < 20 || p.MaxRadiusMeters > 85 || p.MaxRadiusMeters < p.MinRadiusMeters
            || !double.IsFinite(p.MinShallowThicknessMeters) || !double.IsFinite(p.MaxShallowThicknessMeters)
            || p.MinShallowThicknessMeters <= 0 || p.MaxShallowThicknessMeters < p.MinShallowThicknessMeters
            || p.MaxShallowThicknessMeters >= MaximumDepthMeters - 0.01
            || !double.IsFinite(p.RecoverableFraction) || p.RecoverableFraction <= 0 || p.RecoverableFraction > 1
            || !double.IsFinite(p.SurfaceEquivalentThicknessMeters) || p.SurfaceEquivalentThicknessMeters <= 0
            || !double.IsFinite(p.PartialExposureProbability) || p.PartialExposureProbability < 0
            || !double.IsFinite(p.MajorExposureProbability) || p.MajorExposureProbability < 0
            || p.PartialExposureProbability + p.MajorExposureProbability > 1)
            throw new ArgumentOutOfRangeException(nameof(p), "Invalid Quarry geological calibration.");
    }
}
