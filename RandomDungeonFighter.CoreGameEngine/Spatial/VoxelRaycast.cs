using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

public readonly record struct VoxelRayHit(VoxelAddress Cell, double Distance);

/// <summary>Traverses voxel boundaries in canonical segment/local coordinates without flattening the world.</summary>
public static class VoxelRaycast
{
    public static VoxelRayHit? FirstSolid(WorldVolumeQueries world,SpatialCoordinate origin,
        Vector3 direction,double maxDistance)
    {
        if(!double.IsFinite(maxDistance)||maxDistance<0||maxDistance>10000)
            throw new ArgumentOutOfRangeException(nameof(maxDistance));
        var length=direction.Length();
        if(!float.IsFinite(length)||length<=0)throw new ArgumentOutOfRangeException(nameof(direction));
        direction/=length;
        origin=SpatialCoordinateMath.Normalize(origin,world.SegmentSize);
        var cell=VoxelAddress.FromPosition(origin,world.SegmentSize);
        var sx=Math.Sign(direction.X);var sy=Math.Sign(direction.Y);var sz=Math.Sign(direction.Z);
        double dx=sx==0?double.PositiveInfinity:1d/Math.Abs(direction.X);
        double dy=sy==0?double.PositiveInfinity:1d/Math.Abs(direction.Y);
        double dz=sz==0?double.PositiveInfinity:1d/Math.Abs(direction.Z);
        double tx=Boundary(origin.Local.X-cell.X,sx,dx);
        double ty=Boundary(origin.Local.Y-cell.Y,sy,dy);
        double tz=Boundary(origin.Local.Z-cell.Z,sz,dz);
        double distance=0;
        while(distance<=maxDistance)
        {
            if(world.IsSolid(cell))return new(cell,distance);
            distance=Math.Min(tx,Math.Min(ty,tz));
            if(distance>maxDistance)return null;
            // Simultaneous crossings advance together; a ray merely touching an edge does not enter its neighbor.
            int x=0,y=0,z=0;
            if(tx==distance){x=sx;tx+=dx;}
            if(ty==distance){y=sy;ty+=dy;}
            if(tz==distance){z=sz;tz+=dz;}
            cell=cell.Offset(x,y,z,world.SegmentSize);
        }
        return null;
    }

    private static double Boundary(double fraction,int sign,double interval)
        =>sign==0?double.PositiveInfinity:(sign>0?1-fraction:fraction)*interval;
}
