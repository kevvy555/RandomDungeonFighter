using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Align a deliberate inward movement with a real, adjacent carved
/// mouth. All positions and clearance are the same authoritative world voxels.</summary>
public sealed class PhysicalSurfaceEntranceMotion(WorldVolumeQueries world,TerrainMotionSolver clearance)
{
    private static readonly (int X,int Y,int Z)[] Faces=
        [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)];

    public VoxelAddress? FindMouth(VoxelAddress exterior,Vector3 outward)
    {
        if(world.GetKind(exterior)!=SegmentTileKind.Space)return null;
        VoxelAddress? best=null;
        var bestInward=.0001f;
        foreach(var (x,y,z) in Faces)
        {
            var inward=-Vector3.Dot(outward,new Vector3(x,y,z));
            if(inward<=bestInward)continue;
            var candidate=exterior.Offset(x,y,z,world.SegmentSize);
            if(world.GetKind(candidate)!=SegmentTileKind.Open||!world.IsVerticalConnector(candidate))continue;
            best=candidate;
            bestInward=inward;
        }
        return best;
    }

    // Return true when an actual mouth handles this intent, even if blocked:
    // the caller must not fall back to a radial step around a door or actor.
    public bool TryDescend(SpatialCoordinate position,Vector3 outward,float distance,float radius,
        out SpatialCoordinate reached)
        =>TryDescend(position,outward,distance,new PhysicalClearanceShape(radius),out reached);

    public bool TryDescend(SpatialCoordinate position,Vector3 outward,float distance,PhysicalClearanceShape shape,
        out SpatialCoordinate reached)
    {
        reached=position;
        if(distance<=0)return false;
        var exterior=VoxelAddress.FromPosition(position,world.SegmentSize);
        if(FindMouth(exterior,outward) is not { } mouth)return false;
        var toward=PhysicalSight.Difference(mouth.Center,position,world.SegmentSize);
        // Align inside the exterior cell before crossing its shared face.
        // The radius may not fit a direct diagonal around a solid corner.
        var center=PhysicalSight.Difference(exterior.Center,position,world.SegmentSize);
        var normal=PhysicalSight.Difference(mouth.Center,exterior.Center,world.SegmentSize);
        var lateral=center-normal*Vector3.Dot(center,normal);
        if(lateral.LengthSquared()>.000001f)
            toward=lateral;
        if(toward.LengthSquared()<=.000001f)return true;
        var length=toward.Length();
        reached=shape.Sweep(clearance,position,toward*(Math.Min(distance,length)/length),false);
        return true;
    }
}
