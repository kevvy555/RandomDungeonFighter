using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Surface-to-underground entry guards, metadata capture, and collision radii.
/// </summary>
public static class GameSessionUndergroundEntryPolicy
{
    public const float EnterUndergroundCollisionRadius = 0.5f;
    public const float UndergroundTunnelCollisionRadius = 0.35f;
    public const int InitialDigInwardTiles = 1;

    public readonly record struct DigEntryMetadata(
        double DigEntryTheta,
        double DigEntryPhi,
        double DigEntryUnwrappedPhi,
        double DigEntryUnwrappedTheta,
        int LastDigInwardTiles,
        int DigEntryDepthSign,
        long DigEntrySegX,
        long DigEntrySegY,
        int DigEntryCenterTileX,
        int DigEntryCenterTileY,
        double DigEntryZSlice);

    public static bool CanEnterUnderground(bool surfaceMode, CelestialBodyState? digState)
    {
        if (!surfaceMode || digState is null)
            return false;
        return digState.DugCount > 0;
    }

    public static int ResolveSurfaceEntryIndexForDescent(
        int currentSurfaceEntryIndex,
        CelestialBodyState digState,
        SphereRegionShape sphere,
        int segmentSizeTiles,
        double sphereTheta,
        double spherePhi)
    {
        if (currentSurfaceEntryIndex >= 0 || digState.SurfaceEntryPositions.Count == 0)
            return currentSurfaceEntryIndex;

        return GameSessionSurfaceEntryPolicy.FindNearestSurfaceEntryIndex(
            digState, sphere, segmentSizeTiles, sphereTheta, spherePhi);
    }

    public static DigEntryMetadata CaptureEntryMetadata(
        double sphereTheta,
        double spherePhi,
        double unwrappedPhi,
        double unwrappedTheta,
        SegmentAddress segAddr,
        int centerTileX,
        int centerTileY,
        double dirZ,
        double zSliceZ)
        => new(
            sphereTheta,
            spherePhi,
            unwrappedPhi,
            unwrappedTheta,
            InitialDigInwardTiles,
            GameSessionModePolicy.ComputeDigEntryDepthSign(dirZ),
            segAddr.SegX,
            segAddr.SegY,
            centerTileX,
            centerTileY,
            zSliceZ);
}
