using System.Numerics;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Follows the face-connected cells of generated stairs when ordinary
/// horizontal movement meets a tread. No level transition or position snap.</summary>
public sealed class PhysicalStairMotion(WorldVolumeQueries world, TerrainMotionSolver clearance)
{
    private readonly TerrainMotionSolver _rock = new(world);
    private int Size => world.SegmentSize;

    public SpatialCoordinate Advance(SpatialCoordinate position, Vector2 intent, float distance,
        float radius, CelestialBodyState body)
    {
        if (distance <= 0 || intent.LengthSquared() < .00001f) return position;
        var cell = VoxelAddress.FromPosition(position, Size);
        if (world.GetTileType(cell) != VoxelTileType.Stairs) return position;
        var (x,y,z) = cell.ToAbsolute(Size);
        var direction = body.GetDirection(x,y,z);
        if (direction > (byte)CardinalDirection.West) return position;
        var (dx,dy) = RoomShapeGenerator.DirectionOffset((CardinalDirection)direction);
        var along = Vector2.Dot(Vector2.Normalize(intent), new Vector2(dx,dy));
        if (Math.Abs(along) < .7f) return position;
        // Never step around a closed door or an actor when the horizontal rock
        // path is open. Only an actual terrain obstruction warrants stair motion.
        var horizontal = new Vector3(intent.X,intent.Y,0)*distance;
        var ordinary = _rock.Sweep(position,horizontal,radius,false);
        if (Reached(position,horizontal,ordinary)) return position;

        var sign = Math.Sign(along);
        var stepZ = -sign;
        // If a previous small sweep crossed the cell boundary, finish aligning
        // with the current tread before considering another elevation.
        foreach (var offset in new[] { 0, stepZ })
        {
            var tread = cell.Offset(0,0,offset,Size);
            if (world.GetTileType(tread) != VoxelTileType.Stairs) continue;
            var forward = tread.Offset(dx*sign,dy*sign,0,Size);
            if (world.GetKind(forward) != SegmentTileKind.Open) continue;
            var deltaZ = SpatialCoordinateMath.RelativeTo(tread.Center,position,Size).Z;
            if (deltaZ*stepZ <= .0001) continue;
            var lift = new Vector3(0,0,(float)deltaZ);
            var aligned = clearance.Sweep(position,lift,radius,false);
            if (!Reached(position,lift,aligned)) continue;
            var (fx,fy,fz) = SpatialCoordinateMath.RelativeTo(forward.Center,aligned,Size);
            var path = new Vector3((float)fx,(float)fy,(float)fz);
            if (!Reached(aligned,path,clearance.Sweep(aligned,path,radius,false))) continue;
            // Travel at the normal movement budget, not a whole voxel per frame.
            return clearance.Sweep(position,new Vector3(0,0,
                (float)Math.CopySign(Math.Min(distance,Math.Abs(deltaZ)),deltaZ)),radius,false);
        }
        return position;
    }

    private bool Reached(SpatialCoordinate start, Vector3 requested, SpatialCoordinate end)
    {
        var (x,y,z) = SpatialCoordinateMath.RelativeTo(end,start,Size);
        return Math.Abs(x-requested.X)+Math.Abs(y-requested.Y)+Math.Abs(z-requested.Z)<.001;
    }
}
