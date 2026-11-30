using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

/// <summary>One canonical panel segment, spanning its existing one-voxel storey.</summary>
public readonly record struct PhysicalDoorPanel(SpatialCoordinate Hinge,double DirectionX,double DirectionY,int Width)
{
    public const double HalfThickness=.125;

    public static PhysicalDoorPanel FromDoor(DoorInstance door,int size) => FromDoor(door,size,door.CurrentAngleDegrees);

    public static PhysicalDoorPanel FromDoor(DoorInstance door,int size,float angleDegrees)
    {
        if(door.Width<=0)throw new ArgumentOutOfRangeException(nameof(door));
        var (hx,hy)=DoorSwingCalculator.GetHingePosition(door);
        var (nx,ny)=DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
        var anchor=VoxelAddress.FromAbsolute(hx,hy,door.AbsZ,size);
        var hinge=SpatialCoordinateMath.Translate(new SpatialCoordinate(anchor.Segment,
            new LocalPosition(anchor.X,anchor.Y,anchor.Z)),size,
            (Math.Abs(nx)-nx)*.5+Math.Max(0,ny),(Math.Abs(ny)-ny)*.5+Math.Max(0,-nx),0);
        var rotation=DoorSwingCalculator.GetRenderRotationRadians(door,angleDegrees);
        return new(hinge,Math.Cos(rotation),Math.Sin(rotation),door.Width);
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
        var panel=FromDoor(door,1);
        var x=panel.Hinge.Segment.SegX+panel.Hinge.Local.X;
        var y=panel.Hinge.Segment.SegY+panel.Hinge.Local.Y;
        return (x,y,(float)(x+panel.DirectionX*panel.Width),(float)(y+panel.DirectionY*panel.Width));
    }
}
