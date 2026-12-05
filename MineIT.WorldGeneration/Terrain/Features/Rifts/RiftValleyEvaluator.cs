using MineIT.WorldGeneration.Terrain.Features.Mountains;

namespace MineIT.WorldGeneration.Terrain.Features.Rifts;

public readonly record struct RiftValleyContribution(double DepressionMeters, long SourceFeatureId);

public static class RiftValleyEvaluator
{
    private const double AxialEndTaperFraction = 0.14d;

    // Graben cross-section: a broad flat floor bounded by steep-but-gradual walls.
    // The wall span is the horizontal distance over which the cliff eases from full
    // depth up to the surrounding land (kept steep, ~500 m, not an instant drop).
    private const double WallSpanMeters = 500d;

    // Fraction of the half-width that must remain flat floor so narrow troughs keep a
    // recognizable bottom instead of collapsing into a pure V.
    private const double MaxWallSpanFraction = 0.9d;

    // Lateral warp applied to the rim/floor contour so the cliff top is a rough,
    // irregular line rather than a clean drawn edge.
    private const double RimWarpMeters = 160d;

    // Peak roughness added along the walls, as a fraction of the valley depth.
    private const double WallRoughnessFraction = 0.14d;

    // Gentle undulation kept on the floor so it is not perfectly flat.
    private const double FloorUndulationFraction = 0.12d;

    public static RiftValleyContribution Evaluate(
        PlanetDefinition planet,
        Vector3D unitDirection,
        RiftValleyFeature feature)
    {
        if (feature.SpineUnitDirections.Count < 2 || feature.MaxDepthMeters <= 0d)
            return new RiftValleyContribution(0d, feature.FeatureId);

        var troughWidth = Math.Max(feature.TroughWidthMeters, 1d);
        var proximity = MountainRangeSphericalGeometry.DistanceToPolylineMeters(
            unitDirection,
            feature.SpineUnitDirections,
            planet.RadiusMeters);
        if (proximity.DistanceMeters > troughWidth + RimWarpMeters)
            return new RiftValleyContribution(0d, feature.FeatureId);

        // Roughen the rim/floor contour by warping the effective distance so the cliff
        // top is an irregular line, not a clean straight edge.
        var edgeWarp = TerrainNoiseSampler.SampleFractalNoise(
            unitDirection,
            planet.RadiusMeters,
            wavelengthMeters: 900d,
            octaves: 3,
            persistence: 0.5d,
            lacunarity: 2.1d,
            feature.Seed + 401);
        var warpedDistance = proximity.DistanceMeters + (edgeWarp * RimWarpMeters);
        if (warpedDistance >= troughWidth)
            return new RiftValleyContribution(0d, feature.FeatureId);
        if (warpedDistance < 0d)
            warpedDistance = 0d;

        var wallSpan = Math.Min(WallSpanMeters, troughWidth * MaxWallSpanFraction);
        var floorRadius = troughWidth - wallSpan;

        double crossSection;
        double wallFactor;
        if (warpedDistance <= floorRadius)
        {
            crossSection = 1d;
            wallFactor = 0d;
        }
        else
        {
            // Steep-but-gradual cliff: smoothstep from full depth (floor edge) to the
            // surrounding land (rim) across the wall span.
            var wallT = TerrainShapeMath.Clamp01((warpedDistance - floorRadius) / wallSpan);
            crossSection = 1d - SmoothStep(wallT);
            wallFactor = 4d * crossSection * (1d - crossSection); // peaks mid-wall
        }

        crossSection *= ResolveAxialEndEnvelope(proximity.AxialPosition01);
        if (crossSection <= 0d)
            return new RiftValleyContribution(0d, feature.FeatureId);

        var floorUndulation = TerrainNoiseSampler.SampleFractalNoise(
            unitDirection,
            planet.RadiusMeters,
            wavelengthMeters: 1_200d,
            octaves: 2,
            persistence: 0.5d,
            lacunarity: 2.1d,
            feature.Seed + 503);
        var floorFactor = 1d - (FloorUndulationFraction * ((floorUndulation + 1d) * 0.5d));
        var meters = crossSection * feature.MaxDepthMeters * floorFactor;

        if (wallFactor > 0d)
        {
            var wallRoughness = TerrainNoiseSampler.SampleFractalNoise(
                unitDirection,
                planet.RadiusMeters,
                wavelengthMeters: 300d,
                octaves: 3,
                persistence: 0.55d,
                lacunarity: 2.2d,
                feature.Seed + 617);
            meters += wallRoughness * feature.MaxDepthMeters * WallRoughnessFraction * wallFactor;
        }

        return new RiftValleyContribution(Math.Max(0d, meters), feature.FeatureId);
    }

    private static double ResolveAxialEndEnvelope(double axialPosition01)
    {
        var startRamp = SmoothStep(TerrainShapeMath.Clamp01(axialPosition01 / AxialEndTaperFraction));
        var endRamp = SmoothStep(TerrainShapeMath.Clamp01((1d - axialPosition01) / AxialEndTaperFraction));
        const double minimumEnvelope = 0.12d;
        return minimumEnvelope + ((1d - minimumEnvelope) * Math.Min(startRamp, endRamp));
    }

    private static double SmoothStep(double value) => value * value * (3d - (2d * value));
}
