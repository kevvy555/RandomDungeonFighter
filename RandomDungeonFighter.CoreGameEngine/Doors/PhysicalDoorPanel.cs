using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

/// <summary>One canonical panel segment, spanning its existing one-voxel storey.</summary>
public readonly record struct PhysicalDoorPanel(SpatialCoordinate Hinge,double DirectionX,double DirectionY,int Width)
{
    public const double HalfThickness=.125;

    public static PhysicalDoorPanel FromDoor(DoorInstance door,int size) => FromDoor(door,size,door.CurrentAngleDegrees);

    public static PhysicalDoorPanel FromDoor(DoorInstance door,int size,float angleDegrees)
    {
        if(door.Width<=0)throw new ArgumentOutOfRangeException(nameof(door));
        var (nx,ny)=DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
        var horizontal=door.FaceDirection is CardinalDirection.North or CardinalDirection.South;
        // Closed panel covers exactly the registered doorway tiles, including
        // even widths. The hinge stays fixed when the opening side changes.
        var positive=door.HingeSide==DoorHingeSide.Left||
            door.HingeSide!=DoorHingeSide.Right&&(door.FaceDirection is CardinalDirection.North or CardinalDirection.East);
        var dx=horizontal?(positive?1: -1):0;
        var dy=horizontal?0:(positive?1: -1);
        var low=-(door.Width/2);
        var end=positive?low:low+door.Width;
        var anchor=VoxelAddress.FromAbsolute(door.AbsX,door.AbsY,door.AbsZ,size);
        var hinge=SpatialCoordinateMath.Translate(new SpatialCoordinate(anchor.Segment,
            new LocalPosition(anchor.X,anchor.Y,anchor.Z)),size,
            horizontal?end:(nx<0?1:0),horizontal?(ny<0?1:0):end,0);
        var sign=(dx*ny-dy*nx)*(door.SwingDirection==DoorSwingDirection.Left?1:-1);
        var angle=sign*angleDegrees*Math.PI/180;
        return new(hinge,dx*Math.Cos(angle)-dy*Math.Sin(angle),dx*Math.Sin(angle)+dy*Math.Cos(angle),door.Width);
    }

    public bool Overlaps(SpatialCoordinate center,float radius,int size)
    {
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(center,Hinge,size);
        if(z+radius<=0||z-radius>=1)return false;
        var along=Math.Clamp(x*DirectionX+y*DirectionY,0,Width);
        var dx=x-along*DirectionX;var dy=y-along*DirectionY;
        return dx*dx+dy*dy<(radius+HalfThickness)*(radius+HalfThickness);
    }

    /// <summary>Compatibility adapter for legacy planar callers; their coordinate range is unchanged.</summary>
    public static (float AX,float AY,float BX,float BY) LegacyEndpoints(DoorInstance door)
    {
        var (hx,hy)=DoorSwingCalculator.GetHingePosition(door);
        var (nx,ny)=DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
        var x=(float)(hx+(Math.Abs(nx)-nx)*.5+Math.Max(0,ny));
        var y=(float)(hy+(Math.Abs(ny)-ny)*.5+Math.Max(0,-nx));
        var angle=DoorSwingCalculator.GetRenderRotationRadians(door);
        return (x,y,x+MathF.Cos(angle)*door.Width,y+MathF.Sin(angle)*door.Width);
    }
}
