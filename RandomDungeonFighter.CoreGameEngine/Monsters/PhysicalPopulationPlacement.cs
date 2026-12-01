using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Finds supported canonical spawn positions before equipment generation.
/// Only cells belonging to the actual generated level may be used.</summary>
public sealed class PhysicalPopulationPlacement
{
    private readonly CelestialBodyState _body;
    private readonly WorldVolumeQueries _world;
    private readonly SphereDungeonLayout.LevelInfo _level;
    private readonly PhysicalPathfinder _navigation;
    private readonly List<(SpatialCoordinate Position, PhysicalClearanceShape Shape)> _reserved = new();
    private readonly SpatialCoordinate _player;
    private readonly PhysicalClearanceShape _playerShape;
    private readonly Func<MonsterInstance,PhysicalClearanceShape>? _resolveShape;

    public PhysicalPopulationPlacement(CelestialBodyState body, WorldVolumeQueries world,
        SphereDungeonLayout.LevelInfo level, SpatialCoordinate player,
        Func<MonsterInstance,PhysicalClearanceShape>? resolveShape=null,PhysicalClearanceShape? playerShape=null)
    {
        _body = body;
        _world = world;
        _level = level;
        _player = player;
        _resolveShape=resolveShape;
        _playerShape=playerShape??new PhysicalClearanceShape(.49f);
        var terrain = new TerrainMotionSolver(world,
            (p,r) => PhysicalDoorCollision.IsBlocked(body.Doors,p,r,world.SegmentSize),
            (p,half)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,half,world.SegmentSize));
        _navigation = new PhysicalPathfinder(world, terrain);
        foreach (var actor in body.Monsters.Concat(body.DeadMonsters))
            if (actor.UsesPhysicalPosition && actor.IsActive)
                _reserved.Add((actor.Position, Shape(actor)));
    }

    private PhysicalClearanceShape Shape(MonsterInstance actor) =>
        _resolveShape?.Invoke(actor)??new PhysicalClearanceShape(PhysicalActorCollision.Radius(actor.CollisionRadius));

    public bool TryPlace(MonsterInstance actor)
    {
        if (actor.DungeonIndex != _level.DungeonIndex || actor.DepthLevel != _level.Index ||
            !float.IsFinite(actor.X) || !float.IsFinite(actor.Y)) return false;
        var originX = (long)Math.Floor(actor.X);
        var originY = (long)Math.Floor(actor.Y);
        var shape = Shape(actor);
        // Legacy corridor placement and room offsets sometimes land in rock.
        // Search locally in increasing distance, staying in the actual structure type.
        var limit = actor.IsCorridorSpawn ? 4 : Math.Clamp(actor.OriginRoomRadius, 1, 32);
        for (var distance = 0; distance <= limit; distance++)
        for (var dy = -distance; dy <= distance; dy++)
        for (var dx = -distance; dx <= distance; dx++)
        {
            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != distance) continue;
            var cell = VoxelAddress.FromAbsolute(originX + dx, originY + dy, _level.AbsZ, _world.SegmentSize);
            if (PhysicalDungeonLevel.Resolve(_body, cell, _world.SegmentSize) != _level ||
                _world.IsVerticalConnector(cell)) continue;
            var (x,y,z) = cell.ToAbsolute(_world.SegmentSize);
            if (actor.IsCorridorSpawn ? !_body.Structures.IsCorridor(x,y,z) : !_body.Structures.IsRoom(x,y,z))
                continue;
            if (!actor.IsCorridorSpawn &&
                (Math.Abs(x-actor.OriginRoomCenterX) > actor.OriginRoomRadius ||
                 Math.Abs(y-actor.OriginRoomCenterY) > actor.OriginRoomRadius)) continue;
            if (!_navigation.TryGetWaypoint(cell, shape, out var position) ||
                Overlaps(position, shape, _player, _playerShape) ||
                _reserved.Any(p => Overlaps(position, shape, p.Position, p.Shape))) continue;
            actor.SetPhysicalLocation(position, _level.Index, _level.DungeonIndex, _world.SegmentSize);
            _reserved.Add((position, shape));
            return true;
        }
        return false;
    }

    public bool TryPlaceDrop(DroppedItemEntity drop)
    {
        var size = _world.SegmentSize;
        var x = (long)Math.Floor(drop.X); var y = (long)Math.Floor(drop.Y);
        var start = VoxelAddress.FromAbsolute(x,y,_level.AbsZ,size);
        var candidates = _body.DungeonLayout!.Rooms
            .Where(r=>r.DungeonIndex==_level.DungeonIndex && r.LevelIndex==_level.Index)
            .Select(r=>VoxelAddress.FromAbsolute(r.CenterAbsX,r.CenterAbsY,_level.AbsZ,size));
        var playerCell=VoxelAddress.FromPosition(_player,size);
        foreach(var cell in new[] { start }.Concat(candidates).Append(playerCell))
        {
            if(PhysicalDungeonLevel.Resolve(_body,cell,size)!=_level ||
               _world.IsVerticalConnector(cell) || !_navigation.TryGetWaypoint(cell,.05f,out var position))
                continue;
            drop.SetPhysicalLocation(position,_level.Index,_level.DungeonIndex,size);
            return true;
        }
        return false;
    }

    private bool Overlaps(SpatialCoordinate a, PhysicalClearanceShape first, SpatialCoordinate b, PhysicalClearanceShape second)
    {
        // Preserve exact legacy spawn-reservation semantics until scale activation.
        if(!first.Anatomy.HasValue&&!second.Anatomy.HasValue)
        {
            var (x,y,z)=SpatialCoordinateMath.RelativeTo(a,b,_world.SegmentSize);
            var distance=first.Radius+second.Radius;
            return x*x+y*y+z*z<distance*distance;
        }
        return first.Overlaps(PhysicalSight.Difference(a,b,_world.SegmentSize),second);
    }
}
