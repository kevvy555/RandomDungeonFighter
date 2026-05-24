using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Z-slice initialization and delta math for <see cref="GameSessionController.TryChangeZLevel"/>.
/// </summary>
public static class GameSessionZSliceLifecyclePolicy
{
    public static bool NeedsInitialization(double zSliceZ, bool hasSpatialManager)
        => double.IsNaN(zSliceZ) && hasSpatialManager;

    public static double ResolveDefaultZSlice(SegmentAddress playerSegment)
        => playerSegment.SegZ + 0.5;

    public static double ComputeZAfterTileDelta(double zSliceZ, int delta, int segmentSizeTiles)
        => zSliceZ + (delta * (1.0 / segmentSizeTiles));

    public static long ComputeFloorSegmentZ(double zSliceZ)
        => (long)Math.Floor(zSliceZ);

    public static bool ShouldSwapSegmentOnZ(long currentSegZ, long newSegZ)
        => newSegZ != currentSegZ;

    public static SegmentAddress ComputeZSegmentAddress(
        SegmentAddress currentSegment,
        long currentSegZ,
        long newSegZ)
        => currentSegment.Offset(0, 0, newSegZ - currentSegZ);

    public static bool CanPlayerRemainAtZ(
        SphereRegionShape sphere,
        SegmentAddress playerSegment,
        int playerTileX,
        int playerTileY,
        double newZ,
        int segmentSizeTiles)
        => GameSessionMiningPolicy.IsTileInsideSphere(
            sphere, playerSegment, playerTileX, playerTileY, segmentSizeTiles, newZ);
}
