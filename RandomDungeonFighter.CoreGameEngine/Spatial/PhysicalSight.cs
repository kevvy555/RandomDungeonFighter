using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Doors;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Shared physical visibility for AI and melee; both terrain and rotated door panels obstruct.</summary>
public static class PhysicalSight
{
    public static Vector3 Difference(SpatialCoordinate a,SpatialCoordinate b,int size)
    {
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(a,b,size);
        return new((float)x,(float)y,(float)z);
    }

    public static bool IsClear(WorldVolumeQueries world,DoorManager doors,SpatialCoordinate from,
        SpatialCoordinate to,DoorInstance? ignoredDoor=null)
    {
        var delta=Difference(to,from,world.SegmentSize);
        var length=delta.Length();
        if(length<.0001f)return true;
        if(!float.IsFinite(length)||length>10000)return false;
        if(VoxelRaycast.FirstSolid(world,from,delta,length) is not null)return false;
        return FirstDoor(world,doors,from,delta,length,ignoredDoor) is null;
    }

    public static (DoorInstance Door,float Distance)? FirstDoor(WorldVolumeQueries world,DoorManager doors,
        SpatialCoordinate from,Vector3 direction,float reach,DoorInstance? ignoredDoor=null)
    {
        var delta=Vector3.Normalize(direction)*reach;
        (DoorInstance Door,float Distance)? best=null;
        foreach(var door in doors.AllDoors)
        {
            if(!door.IsAlive||door==ignoredDoor)continue;
            var panel=PhysicalDoorPanel.FromDoor(door,world.SegmentSize);
            var (x,y,z)=SpatialCoordinateMath.RelativeTo(from,panel.Hinge,world.SegmentSize);
            var ox=x*panel.DirectionX+y*panel.DirectionY;
            var oy=-x*panel.DirectionY+y*panel.DirectionX;
            var dx=delta.X*panel.DirectionX+delta.Y*panel.DirectionY;
            var dy=-delta.X*panel.DirectionY+delta.Y*panel.DirectionX;
            if(IntersectsBox(new((float)ox,(float)oy,(float)z),new((float)dx,(float)dy,delta.Z),
                new(0,-(float)PhysicalDoorPanel.HalfThickness,0),
                new(panel.Width,(float)PhysicalDoorPanel.HalfThickness,1),out var fraction))
            {
                var distance=fraction*reach;
                if(best is null||distance<best.Value.Distance)best=(door,distance);
            }
        }
        return best;
    }

    /// <summary>Segment-versus-box slab test, in a local coordinate frame.</summary>
    public static bool IntersectsBox(Vector3 origin,Vector3 delta,Vector3 min,Vector3 max)
    {
        return IntersectsBox(origin,delta,min,max,out _);
    }

    private static bool IntersectsBox(Vector3 origin,Vector3 delta,Vector3 min,Vector3 max,out float enter)
    {
        enter=0;float exit=1;
        return Slab(origin.X,delta.X,min.X,max.X,ref enter,ref exit)
            && Slab(origin.Y,delta.Y,min.Y,max.Y,ref enter,ref exit)
            && Slab(origin.Z,delta.Z,min.Z,max.Z,ref enter,ref exit);
    }

    private static bool Slab(float origin,float delta,float min,float max,ref float enter,ref float exit)
    {
        if(Math.Abs(delta)<1e-8f)return origin>=min&&origin<=max;
        var a=(min-origin)/delta;var b=(max-origin)/delta;
        enter=Math.Max(enter,Math.Min(a,b));exit=Math.Min(exit,Math.Max(a,b));
        return enter<=exit;
    }
}
