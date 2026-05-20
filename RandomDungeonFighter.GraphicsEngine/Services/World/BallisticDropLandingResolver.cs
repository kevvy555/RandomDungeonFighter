using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.GraphicsEngine.Services.World;

/// <summary>
/// Snaps ballistic drop targets to the nearest walkable floor tile in the active segment.
/// </summary>
internal static class BallisticDropLandingResolver
{
    private const int MaxSearchRadiusTiles = 6;

    public static DropLocation Resolve(
        GameSessionController session,
        float worldX,
        float worldY,
        int depthLevel,
        int dungeonIndex)
    {
        var world = session.World;
        var segSize = session.Session.Config.SegmentSizeTiles;
        var seg = world.Player.Position.Segment;
        var localX = worldX - seg.SegX * segSize;
        var localY = worldY - seg.SegY * segSize;

        if (world.IsWalkable(localX, localY))
            return new DropLocation(worldX, worldY, depthLevel, dungeonIndex);

        for (var radius = 1; radius <= MaxSearchRadiusTiles; radius++)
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

                    return new DropLocation(
                        seg.SegX * segSize + probeX,
                        seg.SegY * segSize + probeY,
                        depthLevel,
                        dungeonIndex);
                }
            }
        }

        return new DropLocation(worldX, worldY, depthLevel, dungeonIndex);
    }

    public static Func<float, float, int, int, DropLocation> Create(GameSessionController session) =>
        (x, y, depth, dungeon) => Resolve(session, x, y, depth, dungeon);
}
