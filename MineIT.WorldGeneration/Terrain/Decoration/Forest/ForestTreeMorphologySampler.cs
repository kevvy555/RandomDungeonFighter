
namespace MineIT.WorldGeneration.Terrain.Decoration.Forest;

public static class ForestTreeMorphologySampler
{
    private const double SaplingClassWeight = 0.14d;
    private const double MediumClassWeight = 0.56d;
    private const double MatureClassWeight = 0.20d;

    public static ForestTreeMorphology Sample(
        ref int seed,
        ForestSubtypeProfile profile,
        double forestStrength = 1d)
    {
        var ageClassRoll = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
        var spread = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
        var isSapling = ageClassRoll < SaplingClassWeight;
        var isGiant = ageClassRoll >= SaplingClassWeight + MediumClassWeight + MatureClassWeight;
        var maturityT = ResolveMaturityT(ageClassRoll, spread);

        var trunkHeightT = Perturb(ref seed, maturityT, spreadAmount: 0.24d);
        var trunkRadiusT = Perturb(ref seed, maturityT * 0.92d, spreadAmount: 0.20d);
        var crownRadiusT = Perturb(ref seed, maturityT, spreadAmount: 0.30d);
        var crownHeightT = Perturb(ref seed, maturityT * 0.95d, spreadAmount: 0.26d);

        var trunkRadius = Lerp(profile.MinTrunkRadiusMeters, profile.MaxTrunkRadiusMeters, trunkRadiusT);
        var trunkHeight = Lerp(profile.MinTrunkHeightMeters, profile.MaxTrunkHeightMeters, trunkHeightT);
        var crownRadius = Lerp(profile.MinCrownRadiusMeters, profile.MaxCrownRadiusMeters, crownRadiusT);
        var crownHeight = Lerp(profile.MinCrownHeightMeters, profile.MaxCrownHeightMeters, crownHeightT);

        if (forestStrength > 0.70d)
        {
            var denseForestBoost = ((forestStrength - 0.70d) / 0.30d) * 0.18d;
            trunkHeight = Math.Min(profile.MaxTrunkHeightMeters, trunkHeight * (1d + denseForestBoost));
        }

        if (isGiant)
        {
            trunkHeight = Math.Min(profile.MaxTrunkHeightMeters, trunkHeight * 1.10d);
            crownHeight = Math.Min(profile.MaxCrownHeightMeters, crownHeight * 1.15d);
            crownRadius = Math.Min(profile.MaxCrownRadiusMeters, crownRadius * 1.08d);
        }

        ApplyScaleNoise(ref seed, ref trunkRadius, profile.MinTrunkRadiusMeters, profile.MaxTrunkRadiusMeters, amplitude: 0.14d);
        ApplyScaleNoise(ref seed, ref trunkHeight, profile.MinTrunkHeightMeters, profile.MaxTrunkHeightMeters, amplitude: 0.10d);
        ApplyScaleNoise(ref seed, ref crownRadius, profile.MinCrownRadiusMeters, profile.MaxCrownRadiusMeters, amplitude: 0.16d);
        ApplyScaleNoise(ref seed, ref crownHeight, profile.MinCrownHeightMeters, profile.MaxCrownHeightMeters, amplitude: 0.12d);

        var minTotalHeight = isSapling
            ? Math.Max(2d, profile.MinTotalHeightMeters * 0.65d)
            : profile.MinTotalHeightMeters;
        EnforceTotalHeight(profile, minTotalHeight, ref trunkHeight, ref crownHeight);

        var yawRadians = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) * (Math.PI * 2d);
        return new ForestTreeMorphology(trunkHeight, trunkRadius, crownRadius, crownHeight, yawRadians);
    }

    private static double ResolveMaturityT(double ageClassRoll, double spread)
    {
        if (ageClassRoll < SaplingClassWeight)
            return 0.04d + (spread * 0.22d);

        if (ageClassRoll < SaplingClassWeight + MediumClassWeight)
            return 0.30d + (spread * 0.34d);

        if (ageClassRoll < SaplingClassWeight + MediumClassWeight + MatureClassWeight)
            return 0.62d + (spread * 0.24d);

        return 0.84d + (spread * 0.16d);
    }

    private static double Perturb(ref int seed, double center, double spreadAmount)
    {
        var offset = (SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) * 2d - 1d) * spreadAmount;
        return Math.Clamp(center + offset, 0d, 1d);
    }

    private static void ApplyScaleNoise(
        ref int seed,
        ref double value,
        double min,
        double max,
        double amplitude)
    {
        var noise = 1d + ((SurfaceFeatureRegionGrid.NextUnitRandom(ref seed) * 2d - 1d) * amplitude);
        value = Math.Clamp(value * noise, min, max);
    }

    private static void EnforceTotalHeight(
        ForestSubtypeProfile profile,
        double minTotalHeightMeters,
        ref double trunkHeight,
        ref double crownHeight)
    {
        var totalHeight = trunkHeight + crownHeight;
        if (totalHeight < minTotalHeightMeters)
        {
            var scale = minTotalHeightMeters / totalHeight;
            trunkHeight = Math.Min(profile.MaxTrunkHeightMeters, trunkHeight * scale);
            crownHeight = Math.Min(profile.MaxCrownHeightMeters, crownHeight * scale);
            totalHeight = trunkHeight + crownHeight;
            if (totalHeight < minTotalHeightMeters)
            {
                var deficit = minTotalHeightMeters - totalHeight;
                var crownHeadroom = profile.MaxCrownHeightMeters - crownHeight;
                if (crownHeadroom > 0d)
                {
                    var crownBoost = Math.Min(crownHeadroom, deficit);
                    crownHeight += crownBoost;
                    deficit -= crownBoost;
                }

                if (deficit > 0d)
                    trunkHeight = Math.Min(profile.MaxTrunkHeightMeters, trunkHeight + deficit);
            }
        }

        totalHeight = trunkHeight + crownHeight;
        if (totalHeight > profile.MaxTotalHeightMeters)
        {
            var scale = profile.MaxTotalHeightMeters / totalHeight;
            trunkHeight *= scale;
            crownHeight *= scale;
        }
    }

    private static double Lerp(double min, double max, double t) => min + ((max - min) * t);
}
