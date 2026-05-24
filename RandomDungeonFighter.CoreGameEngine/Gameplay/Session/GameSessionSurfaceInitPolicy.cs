using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// First-time surface mode placement on a celestial body sphere.
/// </summary>
public static class GameSessionSurfaceInitPolicy
{
    public const double InitialEquatorTheta = Math.PI / 2.0;
    public const double InitialPhi = 0.0;

    public readonly record struct SurfaceInitState(
        double SphereTheta,
        double SpherePhi,
        double UnwrappedTheta,
        double UnwrappedPhi,
        double WorldZ,
        SegmentAddress Segment,
        float CenterLocalX,
        float CenterLocalY);

    public static SurfaceInitState ComputeInitialState(SphereRegionShape sphere, int segmentSizeTiles)
    {
        var (worldX, worldY, worldZ) = GameSessionSurfaceMovementPolicy.WorldPositionOnSphere(
            sphere, InitialEquatorTheta, InitialPhi);
        var segment = GameSessionSurfaceMovementPolicy.SegmentFromWorldPosition(worldX, worldY, worldZ);
        var half = segmentSizeTiles / 2f;
        return new SurfaceInitState(
            InitialEquatorTheta,
            InitialPhi,
            InitialEquatorTheta,
            InitialPhi,
            worldZ,
            segment,
            half,
            half);
    }
}
