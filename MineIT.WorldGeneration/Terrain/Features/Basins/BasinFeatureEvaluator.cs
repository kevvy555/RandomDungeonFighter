namespace MineIT.WorldGeneration.Terrain.Features.Basins;

public static class BasinFeatureEvaluator
{
    public static BasinEvaluation Evaluate(BasinFeature feature, double localXMeters, double localZMeters)
    {
        var dx = localXMeters - feature.CenterLocalXMeters;
        var dz = localZMeters - feature.CenterLocalZMeters;

        var cos = Math.Cos(-feature.RotationRadians);
        var sin = Math.Sin(-feature.RotationRadians);
        var rx = (dx * cos) - (dz * sin);
        var rz = (dx * sin) + (dz * cos);

        var major = Math.Max(feature.MajorRadiusMeters, 1d);
        var minor = Math.Max(feature.MinorRadiusMeters, 1d);
        var distance01 = Math.Sqrt(((rx * rx) / (major * major)) + ((rz * rz) / (minor * minor)));

        var noise = SampleLocalNoise(localXMeters, localZMeters, feature.IrregularityWavelengthMeters, feature.Seed);
        var rimIrregularity = feature.IrregularityStrength;
        var rimInner = Math.Max(0d, 1d - (feature.ShelfWidthFraction * 2d));
        var preliminaryRimMask = TerrainShapeMath.SmoothBand(distance01, rimInner, 1.0d);
        if (preliminaryRimMask > 0.01d)
            rimIrregularity *= 1d + TerrainTuning.BasinRimIrregularityBoost;

        var effectiveDistance01 = distance01 + (rimIrregularity * (noise - 0.5d));
        if (effectiveDistance01 >= 1d)
            return BasinEvaluation.Empty;

        var depressionExponent = 2d * (1d + feature.FloorFlatness);
        var depressionMask = Math.Pow(1d - effectiveDistance01, depressionExponent);
        var depressionMeters = feature.MaxDepthMeters * depressionMask;

        rimInner = Math.Max(0d, 1d - (feature.ShelfWidthFraction * 2d));
        var rimMask = TerrainShapeMath.SmoothBand(effectiveDistance01, rimInner, 1.0d);
        var rimMeters = feature.RimHeightMeters * rimMask;

        var inRim = rimMask > 0.01d;
        var inDepression = depressionMask > 0.2d && !inRim;
        var inShelf = effectiveDistance01 >= (rimInner * 0.85d) && effectiveDistance01 < rimInner && !inRim;

        var strength = Math.Max(
            depressionMeters / Math.Max(feature.MaxDepthMeters, 1d),
            rimMeters / Math.Max(feature.RimHeightMeters, 1d));

        return new BasinEvaluation(
            depressionMeters,
            rimMeters,
            strength,
            inDepression,
            inRim,
            inShelf,
            effectiveDistance01,
            depressionMask);
    }

    internal static double SampleLocalNoise(double x, double z, double wavelengthMeters, int seed)
    {
        var wavelength = Math.Max(wavelengthMeters, 1d);
        var cellX = (int)Math.Floor(x / wavelength);
        var cellZ = (int)Math.Floor(z / wavelength);
        var fx = (x / wavelength) - cellX;
        var fz = (z / wavelength) - cellZ;

        var n00 = HashToUnit(cellX, cellZ, seed);
        var n10 = HashToUnit(cellX + 1, cellZ, seed);
        var n01 = HashToUnit(cellX, cellZ + 1, seed);
        var n11 = HashToUnit(cellX + 1, cellZ + 1, seed);

        var sx = fx * fx * (3d - (2d * fx));
        var sz = fz * fz * (3d - (2d * fz));
        var nx0 = n00 + (sx * (n10 - n00));
        var nx1 = n01 + (sx * (n11 - n01));
        return nx0 + (sz * (nx1 - nx0));
    }

    private static double HashToUnit(int x, int z, int seed)
    {
        unchecked
        {
            var hash = seed;
            hash = (hash * 397) ^ x;
            hash = (hash * 397) ^ z;
            hash = (hash * 1664525) + 1013904223;
            return (uint)hash / (double)uint.MaxValue;
        }
    }
}
