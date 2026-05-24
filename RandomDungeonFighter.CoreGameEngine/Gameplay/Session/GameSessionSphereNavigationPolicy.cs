using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Sphere distance and player absolute-position math for <see cref="GameSessionController"/>.
/// </summary>
public static class GameSessionSphereNavigationPolicy
{
    /// <summary>
    /// Signed distance from a world point to the sphere surface (negative = inside).
    /// </summary>
    public static double ComputeSurfaceDistance(double px, double py, double pz, SphereRegionShape sphere)
    {
        var dx = px - sphere.CenterX;
        var dy = py - sphere.CenterY;
        var dz = pz - sphere.CenterZ;
        var centerDist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        return centerDist - sphere.Radius;
    }

    /// <summary>
    /// Picks the sphere whose surface is closest to the given world position.
    /// Returns null when <paramref name="spheres"/> is empty.
    /// </summary>
    public static GameSessionController.NearestSphereResult? FindNearestSphere(
        double px,
        double py,
        double pz,
        IReadOnlyList<(Region Region, SphereRegionShape Sphere)> spheres)
    {
        if (spheres.Count == 0)
            return null;

        GameSessionController.NearestSphereResult? nearest = null;
        var bestDist = double.MaxValue;

        foreach (var (region, sphere) in spheres)
        {
            var surfaceDist = ComputeSurfaceDistance(px, py, pz, sphere);
            if (surfaceDist < bestDist)
            {
                bestDist = surfaceDist;
                nearest = new GameSessionController.NearestSphereResult(region, sphere, surfaceDist);
            }
        }

        return nearest;
    }

    /// <summary>
    /// Computes the player's absolute position in segment-coordinate space.
    /// </summary>
    public static (double X, double Y, double Z) GetPlayerAbsolutePosition(
        bool spaceMode,
        double spaceX,
        double spaceY,
        double spaceZ,
        bool surfaceMode,
        double sphereTheta,
        double spherePhi,
        double surfaceAltitude,
        SphereRegionShape? sphere,
        int segmentSizeTiles,
        SegmentAddress playerSeg,
        float playerX,
        float playerY,
        double zSliceZ)
    {
        if (spaceMode)
            return (spaceX, spaceY, spaceZ);

        var tileUnit = 1.0 / segmentSizeTiles;

        if (surfaceMode && sphere is not null)
        {
            var r = sphere.Radius + surfaceAltitude * tileUnit;
            return (
                sphere.CenterX + r * Math.Sin(sphereTheta) * Math.Cos(spherePhi),
                sphere.CenterY + r * Math.Sin(sphereTheta) * Math.Sin(spherePhi),
                sphere.CenterZ + r * Math.Cos(sphereTheta));
        }

        return (
            playerSeg.SegX + playerX * tileUnit,
            playerSeg.SegY + playerY * tileUnit,
            double.IsNaN(zSliceZ) ? playerSeg.SegZ + 0.5 : zSliceZ);
    }
}
