using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Auto Z-slice transition when walking into sphere boundary walls.
/// </summary>
public static class GameSessionAutoZTransitionPolicy
{
    public static bool ShouldAttemptTransition(
        double zSliceZ,
        InputState input,
        float playerX,
        float playerY,
        float collisionRadius,
        Func<float, float, bool> isWalkableAtProbe)
    {
        if (double.IsNaN(zSliceZ))
            return false;

        var (dx, dy) = GameSessionMovementPolicy.GetCardinalMovementDirection(input);
        if (dx == 0 && dy == 0)
            return false;

        var probeDistance = collisionRadius + 0.15f;
        var probeX = playerX + dx * probeDistance;
        var probeY = playerY + dy * probeDistance;
        return !isWalkableAtProbe(probeX, probeY);
    }

    public static ReadOnlySpan<int> ZLevelSearchOrder(double zSliceZ, double sphereCenterZ) =>
        zSliceZ >= sphereCenterZ ? [-1, 1] : [1, -1];

    public static bool CanTransitionToZ(
        SphereRegionShape sphere,
        SegmentAddress seg,
        int segmentSizeTiles,
        int probeTileX,
        int probeTileY,
        int currentTileX,
        int currentTileY,
        double candidateZ)
    {
        if (!GameSessionMiningPolicy.IsTileInsideSphere(sphere, seg, probeTileX, probeTileY, segmentSizeTiles, candidateZ))
            return false;
        return GameSessionMiningPolicy.IsTileInsideSphere(sphere, seg, currentTileX, currentTileY, segmentSizeTiles, candidateZ);
    }
}
