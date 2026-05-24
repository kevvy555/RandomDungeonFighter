using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Underground-to-surface transition state for <see cref="GameSessionController.TrySurfaceExit"/>.
/// </summary>
public static class GameSessionSurfaceExitPolicy
{
    public readonly record struct SurfaceExitState(
        double SphereTheta,
        double SpherePhi,
        double UnwrappedPhi,
        double UnwrappedTheta,
        double ZSliceZ,
        SegmentAddress Segment,
        float FracPhi,
        float FracTheta);

    public static double ComputeSurfaceAngularStep(int segmentSizeTiles, double sphereRadius)
        => 1.0 / (segmentSizeTiles * sphereRadius);

    /// <summary>
    /// Recovers surface angles and player placement after leaving underground mode.
    /// </summary>
    public static SurfaceExitState BuildExitState(
        SphereRegionShape sphere,
        SegmentAddress playerSegment,
        float playerX,
        float playerY,
        double zSliceZ,
        int segmentSizeTiles,
        double digEntryTheta,
        double digEntryPhi,
        double digEntryUnwrappedPhi,
        double digEntryUnwrappedTheta)
    {
        var recovered = GameSessionModePolicy.RecoverSurfaceAnglesFromWorldPosition(
            sphere,
            playerSegment,
            playerX,
            playerY,
            zSliceZ,
            segmentSizeTiles,
            digEntryTheta,
            digEntryPhi,
            digEntryUnwrappedPhi,
            digEntryUnwrappedTheta);

        var (_, _, surfaceWorldZ, segment) = GameSessionModePolicy.ComputeSurfaceWorldPosition(
            sphere, recovered.SphereTheta, recovered.SpherePhi);

        var angStep = ComputeSurfaceAngularStep(segmentSizeTiles, sphere.Radius);
        var (fracPhi, fracTheta) = GameSessionMovementPolicy.ComputeSurfaceFractionalOffsets(
            recovered.UnwrappedPhi, recovered.UnwrappedTheta, angStep);

        return new SurfaceExitState(
            recovered.SphereTheta,
            recovered.SpherePhi,
            recovered.UnwrappedPhi,
            recovered.UnwrappedTheta,
            surfaceWorldZ,
            segment,
            fracPhi,
            fracTheta);
    }

    public static (float LocalX, float LocalY) ComputeExitLocalPosition(
        int segmentSizeTiles,
        float fracPhi,
        float fracTheta)
        => GameSessionSurfaceMovementPolicy.SurfacePlayerLocalPosition(segmentSizeTiles, fracPhi, fracTheta);
}
