
namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

internal readonly record struct MountainRangeContribution(
    double Meters,
    double UpliftMask,
    long SourceFeatureId);

internal static class MountainRangeEvaluator
{
    private const double FoothillAmplitudeFraction = 0.32d;
    private const double FoothillFalloffPower = 1.2d;
    private const double AxialEnvelopeFloor = 0.10d;

    public static MountainRangeContribution EvaluateRange(
        PlanetDefinition planet,
        Vector3D unitDirection,
        MountainRangeFeature range,
        double pointX,
        double pointZ)
    {
        var main = range.SpineUnitDirections.Count >= 2
            ? EvaluateSphericalPolyline(
                planet,
                unitDirection,
                range.SpineUnitDirections,
                range.Passes,
                range.CoreWidthMeters,
                range.FoothillWidthMeters,
                range.MaxHeightMeters,
                range.FalloffPower,
                range.RidgeSharpness,
                range.PeakDensity,
                range.Seed,
                range.FeatureId)
            : EvaluatePolyline(
                planet,
                unitDirection,
                range.SpinePoints,
                range.Passes,
                range.CoreWidthMeters,
                range.FoothillWidthMeters,
                range.MaxHeightMeters,
                range.FalloffPower,
                range.RidgeSharpness,
                range.PeakDensity,
                range.Seed,
                pointX,
                pointZ,
                range.FeatureId);

        var best = main;
        foreach (var spur in range.Spurs)
        {
            var spurContribution = EvaluatePolyline(
                planet,
                unitDirection,
                spur.Points,
                Array.Empty<MountainRangePass>(),
                range.CoreWidthMeters * spur.WidthScale,
                range.FoothillWidthMeters * spur.WidthScale,
                range.MaxHeightMeters * spur.HeightScale,
                range.FalloffPower,
                range.RidgeSharpness,
                range.PeakDensity,
                range.Seed + 17,
                pointX,
                pointZ,
                range.FeatureId);

            if (spurContribution.Meters > best.Meters)
                best = spurContribution;
        }

        return best;
    }

    private static MountainRangeContribution EvaluateSphericalPolyline(
        PlanetDefinition planet,
        Vector3D unitDirection,
        IReadOnlyList<Vector3D> spineDirections,
        IReadOnlyList<MountainRangePass> passes,
        double coreWidthMeters,
        double foothillWidthMeters,
        double maxHeightMeters,
        double falloffPower,
        double ridgeSharpness,
        double peakDensity,
        int seed,
        long featureId)
    {
        if (spineDirections.Count < 2 || maxHeightMeters <= 0d)
            return new MountainRangeContribution(0d, 0d, featureId);

        var polyline = MountainRangeSphericalGeometry.DistanceToPolylineMeters(
            unitDirection,
            spineDirections,
            planet.RadiusMeters);
        if (polyline.DistanceMeters > foothillWidthMeters)
            return new MountainRangeContribution(0d, 0d, featureId);

        var coreDistance01 = TerrainShapeMath.Clamp01(polyline.DistanceMeters / Math.Max(coreWidthMeters, 1d));
        var coreMask = Math.Pow(1d - coreDistance01, falloffPower);

        var foothillDistance01 = TerrainShapeMath.Clamp01(polyline.DistanceMeters / Math.Max(foothillWidthMeters, 1d));
        var foothillMask = Math.Pow(1d - foothillDistance01, FoothillFalloffPower) * FoothillAmplitudeFraction;

        var upliftMask = Math.Max(coreMask, foothillMask);
        if (upliftMask <= 0d)
            return new MountainRangeContribution(0d, 0d, featureId);

        upliftMask *= ResolvePassFactor(passes, polyline.AxialPosition01, polyline.DistanceMeters, coreWidthMeters);
        if (upliftMask <= 0d)
            return new MountainRangeContribution(0d, 0d, featureId);

        upliftMask *= ResolveAxialEnvelope(polyline.AxialPosition01);
        if (upliftMask <= 0d)
            return new MountainRangeContribution(0d, 0d, featureId);

        var profile = planet.Terrain.Profile;
        var ridgeWavelength = profile.MountainRidgeWavelengthMeters / Math.Max(peakDensity, 0.25d);
        var ridge = TerrainNoiseSampler.SampleRidgedNoise(
            unitDirection,
            planet.RadiusMeters,
            ridgeWavelength,
            octaves: peakDensity > 0.85d ? 4 : 3,
            persistence: 0.58,
            lacunarity: 2.1,
            seed);
        var effectiveSharpness = Math.Min(ridgeSharpness, 2.15d);
        var shapedRidge = 0.34d + (0.66d * Math.Pow(TerrainShapeMath.Clamp01(ridge), effectiveSharpness));

        var peakEnvelope = SamplePeakEnvelope(planet, unitDirection, polyline.AxialPosition01, seed + 911);
        var meters = upliftMask * maxHeightMeters * shapedRidge * peakEnvelope;
        return new MountainRangeContribution(meters, upliftMask, featureId);
    }

    private static MountainRangeContribution EvaluatePolyline(
        PlanetDefinition planet,
        Vector3D unitDirection,
        IReadOnlyList<SurfaceFeaturePoint> points,
        IReadOnlyList<MountainRangePass> passes,
        double coreWidthMeters,
        double foothillWidthMeters,
        double maxHeightMeters,
        double falloffPower,
        double ridgeSharpness,
        double peakDensity,
        int seed,
        double pointX,
        double pointZ,
        long featureId)
    {
        if (points.Count < 2 || maxHeightMeters <= 0d)
            return new MountainRangeContribution(0d, 0d, featureId);

        var polyline = TerrainShapeMath.DistanceToPolylineMeters(pointX, pointZ, points);
        if (polyline.DistanceMeters > foothillWidthMeters)
            return new MountainRangeContribution(0d, 0d, featureId);

        var coreDistance01 = TerrainShapeMath.Clamp01(polyline.DistanceMeters / Math.Max(coreWidthMeters, 1d));
        var coreMask = Math.Pow(1d - coreDistance01, falloffPower);

        var foothillDistance01 = TerrainShapeMath.Clamp01(polyline.DistanceMeters / Math.Max(foothillWidthMeters, 1d));
        var foothillMask = Math.Pow(1d - foothillDistance01, FoothillFalloffPower) * FoothillAmplitudeFraction;

        var upliftMask = Math.Max(coreMask, foothillMask);
        if (upliftMask <= 0d)
            return new MountainRangeContribution(0d, 0d, featureId);

        upliftMask *= ResolvePassFactor(passes, polyline.AxialPosition01, polyline.DistanceMeters, coreWidthMeters);
        if (upliftMask <= 0d)
            return new MountainRangeContribution(0d, 0d, featureId);

        upliftMask *= ResolveAxialEnvelope(polyline.AxialPosition01);
        if (upliftMask <= 0d)
            return new MountainRangeContribution(0d, 0d, featureId);

        var profile = planet.Terrain.Profile;
        var ridgeWavelength = profile.MountainRidgeWavelengthMeters / Math.Max(peakDensity, 0.25d);
        var ridge = TerrainNoiseSampler.SampleRidgedNoise(
            unitDirection,
            planet.RadiusMeters,
            ridgeWavelength,
            octaves: peakDensity > 0.85d ? 4 : 3,
            persistence: 0.58,
            lacunarity: 2.1,
            seed);
        var effectiveSharpness = Math.Min(ridgeSharpness, 2.15d);
        var shapedRidge = 0.34d + (0.66d * Math.Pow(TerrainShapeMath.Clamp01(ridge), effectiveSharpness));

        var peakEnvelope = SamplePeakEnvelope(planet, unitDirection, polyline.AxialPosition01, seed + 911);
        var meters = upliftMask * maxHeightMeters * shapedRidge * peakEnvelope;
        return new MountainRangeContribution(meters, upliftMask, featureId);
    }

    private static double SamplePeakEnvelope(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double axialPosition01,
        int seed)
    {
        var profile = planet.Terrain.Profile;
        var warped = TerrainNoiseSampler.Warp(unitDirection, planet.RadiusMeters, planet.Terrain.Seed, profile);
        var alongSpine = TerrainNoiseSampler.SampleFractalNoise(
            warped,
            planet.RadiusMeters,
            wavelengthMeters: 1_800d,
            octaves: 2,
            persistence: 0.5,
            lacunarity: 2.1,
            seed);
        var alongSpine01 = (alongSpine + 1d) * 0.5d;
        var axialBlend = Math.Sin(axialPosition01 * Math.PI);
        var localPeaks = TerrainNoiseSampler.SampleFractalNoise(
            warped,
            planet.RadiusMeters,
            wavelengthMeters: 650d,
            octaves: 2,
            persistence: 0.55,
            lacunarity: 2.2,
            seed + 1_403);
        var localPeak01 = (localPeaks + 1d) * 0.5d;
        return Math.Clamp(
            0.18d + (0.82d * ((alongSpine01 * 0.45d) + (axialBlend * 0.35d) + (localPeak01 * 0.20d))),
            0.18d,
            1.28d);
    }

    private static double ResolvePassFactor(
        IReadOnlyList<MountainRangePass> passes,
        double axialPosition01,
        double distanceMeters,
        double coreWidthMeters)
    {
        if (passes.Count == 0)
            return 1d;

        var factor = 1d;
        foreach (var pass in passes)
        {
            var axialDelta = Math.Abs(axialPosition01 - pass.AxialPosition01);
            if (axialDelta > 0.12d)
                continue;

            var axialWeight = 1d - (axialDelta / 0.12d);
            var passDistance01 = TerrainShapeMath.Clamp01(distanceMeters / Math.Max(pass.WidthMeters, coreWidthMeters * 0.5d));
            var passWeight = (1d - passDistance01) * axialWeight;
            var passFactor = 1d - (passWeight * (1d - pass.DepthFactor));
            factor = Math.Min(factor, passFactor);
        }

        return factor;
    }

    private static double ResolveAxialEnvelope(double axialPosition01) =>
        AxialEnvelopeFloor + ((1d - AxialEnvelopeFloor) * Math.Sin(axialPosition01 * Math.PI));
}
