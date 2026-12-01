using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Initial placement for a new campaign that starts inside a dungeon.
/// It selects existing generated geometry; there is no travel teleport or second world.</summary>
public static class PhysicalDungeonStart
{
    public static ControllerSnapshot CreateSnapshot(GameSession session, Guid bodyId,
        PhysicalClearanceShape? playerShape=null)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!session.IsPhysicalOnly || session.GetDigState(bodyId) is not { DungeonLayout: { } layout } body)
            throw new InvalidOperationException("The starting celestial body has no physical dungeon.");

        var size = session.Config.SegmentSizeTiles;
        var world = new WorldVolumeQueries(size, session.CreateVolume);
        var terrain = new TerrainMotionSolver(world,
            (position, radius) => PhysicalDoorCollision.IsBlocked(body.Doors, position, radius, size),
            (position, half) => PhysicalDoorCollision.IsBlocked(body.Doors, position, half, size));
        var navigation = new PhysicalPathfinder(world, terrain);
        var shape = playerShape??new PhysicalClearanceShape(PhysicalActorCollision.Radius(session.World.Player.CollisionRadius));

        foreach (var level in layout.Levels.OrderBy(l => l.DungeonIndex).ThenBy(l => l.Index))
        {
            var rooms = layout.Rooms.Where(r => r.DungeonIndex == level.DungeonIndex && r.LevelIndex == level.Index)
                .OrderBy(r => r.CenterAbsX).ThenBy(r => r.CenterAbsY);
            foreach (var room in rooms)
            {
                var cell = VoxelAddress.FromAbsolute(room.CenterAbsX, room.CenterAbsY, level.AbsZ, size);
                if (PhysicalDungeonLevel.Resolve(body, cell, size) != level ||
                    world.IsVerticalConnector(cell) || !world.IsSolid(cell.Offset(0, 0, -1, size)) ||
                    !navigation.TryGetWaypoint(cell, shape, out var position))
                    continue;

                return new ControllerSnapshot
                {
                    Physical = new(position, PhysicalMovementContext.Underground, bodyId, 0, 0, 0, 0, 0),
                    UndergroundMode = true,
                    SurfaceModeChecked = true
                };
            }
        }
        throw new InvalidOperationException("No supported dungeon starting room was generated. Adjust the configuration or seed.");
    }
}
