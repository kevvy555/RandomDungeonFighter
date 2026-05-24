using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Blood pool radius and flow geometry extracted from <see cref="BloodPoolManager"/>.
/// </summary>
public static class BloodPoolGeometryPolicy
{
    public const float RadiusPerSqrtLitre = 0.6f;
    public const float FlowExtensionRatioMin = 1.5f;
    public const float FlowExtensionRatioMax = 3.0f;
    public const double FlowVolumeMaxLitres = 2.0;
    public const int BlobCount = 7;

    public static float ComputeMaxRadiusTiles(double bloodLitres) =>
        (float)Math.Sqrt(Math.Max(bloodLitres, 0.001)) * RadiusPerSqrtLitre;

    public static void RecalcGeometry(
        double totalDrainedLitres,
        double maxRadiusTiles,
        out float currentRadiusTiles,
        out float flowExtensionTiles)
    {
        var sqrtDrained = (float)Math.Sqrt(Math.Max(totalDrainedLitres, 0.0));
        currentRadiusTiles = Math.Min(sqrtDrained * RadiusPerSqrtLitre, (float)maxRadiusTiles);

        var volumeT = (float)Math.Clamp(totalDrainedLitres / FlowVolumeMaxLitres, 0.0, 1.0);
        var flowRatio = FlowExtensionRatioMin + (FlowExtensionRatioMax - FlowExtensionRatioMin) * volumeT;
        flowExtensionTiles = currentRadiusTiles * flowRatio;
    }

    public static bool PoolsOverlap(
        float ax, float ay, float aRadius,
        float bx, float by, float bRadius,
        int aDepth, int bDepth,
        int aDungeon, int bDungeon)
    {
        if (aDepth != bDepth || aDungeon != bDungeon)
            return false;
        if (aRadius <= 0f || bRadius <= 0f)
            return false;

        var dx = ax - bx;
        var dy = ay - by;
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        return dist < aRadius + bRadius;
    }

    public static bool IsDrainComplete(double remainingRatio) => remainingRatio <= 0.0;
}
