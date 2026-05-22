using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.GraphicsEngine.Services.World;

/// <summary>
/// Snaps ballistic drop targets to walkable floor tiles near the requested origin.
/// </summary>
internal static class BallisticDropLandingResolver
{
    private const int MaxSearchRadiusTiles = 12;

    /// <summary>Default severed-limb scatter uses a tight radius so parts stay in the current room.</summary>
    internal const float SeveredLimbScatterRadiusTiles = 2f;

    public static DropLocation Resolve(
        GameSessionController session,
        float worldX,
        float worldY,
        int depthLevel,
        int dungeonIndex) =>
        ResolveNear(session, worldX, worldY, depthLevel, dungeonIndex, MaxSearchRadiusTiles);

    /// <summary>
    /// Snaps to walkable floor within <paramref name="maxRadiusTiles"/> of the origin (never teleports to distant rooms).
    /// </summary>
    public static DropLocation ResolveNear(
        GameSessionController session,
        float worldX,
        float worldY,
        int depthLevel,
        int dungeonIndex,
        float maxRadiusTiles)
    {
        var world = session.World;
        var segSize = session.Session.Config.SegmentSizeTiles;
        var seg = world.Player.Position.Segment;
        var localX = worldX - seg.SegX * segSize;
        var localY = worldY - seg.SegY * segSize;
        var maxRadius = Math.Max(0, (int)Math.Ceiling(maxRadiusTiles));

        if (world.IsWalkable(localX, localY))
            return new DropLocation(worldX, worldY, depthLevel, dungeonIndex);

        for (var radius = 1; radius <= maxRadius; radius++)
        {
            for (var dx = -radius; dx <= radius; dx++)
            {
                for (var dy = -radius; dy <= radius; dy++)
                {
                    if (Math.Abs(dx) != radius && Math.Abs(dy) != radius)
                        continue;

                    var probeX = localX + dx;
                    var probeY = localY + dy;
                    if (!world.IsWalkable(probeX, probeY))
                        continue;

                    return ToWorldDropLocation(seg, segSize, probeX, probeY, depthLevel, dungeonIndex);
                }
            }
        }

        if (TryFindNearestWalkable(world, localX, localY, maxRadius, out var nearestLocalX, out var nearestLocalY))
            return ToWorldDropLocation(seg, segSize, nearestLocalX, nearestLocalY, depthLevel, dungeonIndex);

        return new DropLocation(worldX, worldY, depthLevel, dungeonIndex);
    }

    public static Func<float, float, int, int, DropLocation> Create(GameSessionController session) =>
        (x, y, depth, dungeon) => Resolve(session, x, y, depth, dungeon);

    public static (float WorldX, float WorldY) SnapWorld(
        GameSessionController session,
        float worldX,
        float worldY,
        int depthLevel,
        int dungeonIndex) =>
        SnapWorldNear(session, worldX, worldY, depthLevel, dungeonIndex, MaxSearchRadiusTiles);

    public static (float WorldX, float WorldY) SnapWorldNear(
        GameSessionController session,
        float worldX,
        float worldY,
        int depthLevel,
        int dungeonIndex,
        float maxRadiusTiles)
    {
        var loc = ResolveNear(session, worldX, worldY, depthLevel, dungeonIndex, maxRadiusTiles);
        return (loc.WorldX, loc.WorldY);
    }

    private static DropLocation ToWorldDropLocation(
        SegmentAddress seg,
        int segSize,
        float localX,
        float localY,
        int depthLevel,
        int dungeonIndex) =>
        new(seg.SegX * segSize + localX, seg.SegY * segSize + localY, depthLevel, dungeonIndex);

    private static bool TryFindNearestWalkable(
        SegmentWorld world,
        float localX,
        float localY,
        int maxRadius,
        out float nearestX,
        out float nearestY)
    {
        nearestX = localX;
        nearestY = localY;
        var bestDistSq = float.MaxValue;
        var found = false;

        for (var dx = -maxRadius; dx <= maxRadius; dx++)
        {
            for (var dy = -maxRadius; dy <= maxRadius; dy++)
            {
                var probeX = localX + dx;
                var probeY = localY + dy;
                if (!world.IsWalkable(probeX, probeY))
                    continue;

                var distSq = dx * dx + dy * dy;
                if (distSq >= bestDistSq)
                    continue;

                bestDistSq = distSq;
                nearestX = probeX;
                nearestY = probeY;
                found = true;
            }
        }

        return found;
    }
}
