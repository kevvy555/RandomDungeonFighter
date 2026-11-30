using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Legacy nearby yield scatter, constrained to actual reachable physical
/// free space. Never deposits a chunk behind a wall or a swung door.</summary>
public static class PhysicalMiningYieldPlacement
{
    public static SpatialCoordinate Find(WorldVolumeQueries world,DoorManager doors,
        SpatialCoordinate origin,int seed)
    {
        var rng=new Random(seed);
        var clearance=new TerrainMotionSolver(world,(p,r)=>PhysicalDoorCollision.IsBlocked(doors,p,r,world.SegmentSize));
        var originCell=VoxelAddress.FromPosition(origin,world.SegmentSize);
        for(var i=0;i<12;i++)
        {
            var angle=rng.NextDouble()*Math.Tau;
            var distance=.5+rng.NextDouble();
            var offset=new Vector3((float)(Math.Cos(angle)*distance),(float)(Math.Sin(angle)*distance),0);
            var candidate=SpatialCoordinateMath.Translate(origin,world.SegmentSize,offset.X,offset.Y,0);
            if(VoxelAddress.FromPosition(candidate,world.SegmentSize)==originCell)continue;
            if(clearance.CanOccupy(candidate,.04f)&&PhysicalSight.IsClear(world,doors,origin,candidate))
                return candidate;
        }
        // A narrow passage may have no safe scatter point; the player cell is
        // still accessible. Do not discard the already extracted material.
        return origin;
    }
}
