namespace MineIT.WorldGeneration.Terrain.Height;

/// <summary>
/// Shared central-difference slope from four neighboring height samples (Rule 7C / mesh-derived slope).
/// </summary>
internal static class SurfaceSlopeKernel
{
    public static double ComputeCentralDifference(
        double heightLeftMeters,
        double heightRightMeters,
        double heightDownMeters,
        double heightUpMeters,
        double spacingMeters)
    {
        if (spacingMeters <= 0d)
            return 0d;

        var dzDx = (heightRightMeters - heightLeftMeters) / (2d * spacingMeters);
        var dzDz = (heightUpMeters - heightDownMeters) / (2d * spacingMeters);
        return Math.Sqrt((dzDx * dzDx) + (dzDz * dzDz));
    }
}
