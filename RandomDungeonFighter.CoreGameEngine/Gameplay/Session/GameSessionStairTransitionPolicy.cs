using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Stair Z-level transition planning for underground mode.
/// </summary>
public static class GameSessionStairTransitionPolicy
{
    public const float MinMovementAlignment = 0.3f;
    public const float TransitionCooldownSecs = 0.15f;

    public readonly record struct StairTransitionPlan(
        int ZDelta,
        long SnapAbsX,
        long SnapAbsY,
        int SnapLocalX,
        int SnapLocalY);

    /// <summary>
    /// Cardinal descent direction from stored direction byte (0=N, 1=E, 2=S, 3=W).
    /// </summary>
    public static (int DirX, int DirY)? DirectionFromByte(byte dirByte) =>
        dirByte switch
        {
            0 => (0, -1),
            1 => (1, 0),
            2 => (0, 1),
            3 => (-1, 0),
            _ => null
        };

    /// <summary>
    /// Infers stair descent direction from adjacent treads when direction byte is unset.
    /// </summary>
    public static (int DirX, int DirY)? InferStairDirection(
        CelestialBodyState digState,
        long absX,
        long absY,
        long absZ)
    {
        ReadOnlySpan<(int dx, int dy)> cardinals = [(0, -1), (1, 0), (0, 1), (-1, 0)];
        foreach (var (ddx, ddy) in cardinals)
        {
            if (digState.IsStairs(absX + ddx, absY + ddy, absZ - 1))
                return (ddx, ddy);
        }

        foreach (var (ddx, ddy) in cardinals)
        {
            if (digState.IsStairs(absX + ddx, absY + ddy, absZ + 1))
                return (-ddx, -ddy);
        }

        return null;
    }

    public static (int DirX, int DirY)? ResolveStairDirection(
        CelestialBodyState digState,
        long absX,
        long absY,
        long absZ)
    {
        var dirByte = digState.GetDirection(absX, absY, absZ);
        if (dirByte <= 3)
            return DirectionFromByte(dirByte);

        return InferStairDirection(digState, absX, absY, absZ);
    }

    public static bool IsAlignedWithStair(float moveDirX, float moveDirY, int stairDirX, int stairDirY)
    {
        var dot = moveDirX * stairDirX + moveDirY * stairDirY;
        return Math.Abs(dot) >= MinMovementAlignment;
    }

    /// <summary>
    /// Z delta when moving in descent (+dot) or ascent (-dot) direction along the stair run.
    /// </summary>
    public static int ComputeZDelta(float moveDotWithStair) => moveDotWithStair > 0 ? -1 : 1;

    public static bool HasTraversableTargetAtZ(
        CelestialBodyState digState,
        long absX,
        long absY,
        long nextAbsX,
        long nextAbsY,
        long targetZ)
        => digState.IsStairs(nextAbsX, nextAbsY, targetZ)
           || digState.IsStairs(absX, absY, targetZ)
           || digState.IsDug(nextAbsX, nextAbsY, targetZ)
           || digState.IsDug(absX, absY, targetZ);

    public static (long SnapAbsX, long SnapAbsY) ResolveSnapPosition(
        CelestialBodyState digState,
        long absX,
        long absY,
        long nextAbsX,
        long nextAbsY,
        long targetZ)
    {
        if (digState.IsDug(nextAbsX, nextAbsY, targetZ))
            return (nextAbsX, nextAbsY);
        return (absX, absY);
    }

    public static (int LocalX, int LocalY) ClampSnapToSegment(
        long snapAbsX,
        long snapAbsY,
        SegmentAddress seg,
        int segmentSizeTiles)
    {
        var localX = Math.Clamp((int)(snapAbsX - seg.SegX * segmentSizeTiles), 0, segmentSizeTiles - 1);
        var localY = Math.Clamp((int)(snapAbsY - seg.SegY * segmentSizeTiles), 0, segmentSizeTiles - 1);
        return (localX, localY);
    }

    /// <summary>
    /// Plans a stair transition when the player stands on stairs and moves along the run.
    /// </summary>
    public static StairTransitionPlan? TryPlanTransition(
        CelestialBodyState digState,
        InputState input,
        SegmentAddress seg,
        long absX,
        long absY,
        long absZ,
        int segmentSizeTiles)
    {
        if (!digState.IsStairs(absX, absY, absZ))
            return null;

        var (mdx, mdy) = GameSessionMovementPolicy.GetCardinalMovementDirection(input);
        if (mdx == 0 && mdy == 0)
            return null;

        var stairDir = ResolveStairDirection(digState, absX, absY, absZ);
        if (stairDir is not { } dir)
            return null;

        var dot = mdx * dir.DirX + mdy * dir.DirY;
        if (!IsAlignedWithStair(mdx, mdy, dir.DirX, dir.DirY))
            return null;

        var zDelta = ComputeZDelta(dot);
        var targetZ = absZ + zDelta;
        var stepSign = dot > 0 ? 1 : -1;
        var nextAbsX = absX + (long)(dir.DirX * stepSign);
        var nextAbsY = absY + (long)(dir.DirY * stepSign);

        if (!HasTraversableTargetAtZ(digState, absX, absY, nextAbsX, nextAbsY, targetZ))
            return null;

        var (snapX, snapY) = ResolveSnapPosition(digState, absX, absY, nextAbsX, nextAbsY, targetZ);
        var (localX, localY) = ClampSnapToSegment(snapX, snapY, seg, segmentSizeTiles);
        return new StairTransitionPlan(zDelta, snapX, snapY, localX, localY);
    }
}
