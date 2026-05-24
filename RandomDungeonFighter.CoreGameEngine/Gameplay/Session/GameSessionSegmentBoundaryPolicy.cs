using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Segment boundary crossing detection and local position wrap for <see cref="GameSessionController"/>.
/// </summary>
public static class GameSessionSegmentBoundaryPolicy
{
    public readonly record struct SegmentCrossing(int DeltaSegX, int DeltaSegY, float WrappedX, float WrappedY);

    /// <summary>
    /// True when local player coordinates lie outside [0, segmentSize).
    /// </summary>
    public static bool TryGetSegmentCrossing(
        float playerX,
        float playerY,
        int segmentSizeTiles,
        out SegmentCrossing crossing)
    {
        var dsx = 0;
        var dsy = 0;
        if (playerX < 0) dsx = -1;
        else if (playerX >= segmentSizeTiles) dsx = 1;
        if (playerY < 0) dsy = -1;
        else if (playerY >= segmentSizeTiles) dsy = 1;

        if (dsx == 0 && dsy == 0)
        {
            crossing = default;
            return false;
        }

        crossing = new SegmentCrossing(
            dsx, dsy,
            playerX - (dsx * segmentSizeTiles),
            playerY - (dsy * segmentSizeTiles));
        return true;
    }

    public static SegmentAddress OffsetSegment(SegmentAddress seg, int deltaSegX, int deltaSegY)
        => seg.Offset(deltaSegX, deltaSegY, 0);

    /// <summary>
    /// Clamps the player to the walkable interior when a segment swap is blocked.
    /// </summary>
    public static (float X, float Y) ClampToSegmentInterior(float playerX, float playerY, int segmentSizeTiles)
        => (
            Math.Clamp(playerX, 0.5f, segmentSizeTiles - 0.5f),
            Math.Clamp(playerY, 0.5f, segmentSizeTiles - 0.5f));
}
