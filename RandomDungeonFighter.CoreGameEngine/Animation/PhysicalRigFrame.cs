using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Upright rig frame expressed in canonical tile coordinates.
/// All world translations retain segment/local precision. The scale argument
/// is tiles per anatomy metre, taken from the shared physical snapshot.</summary>
public readonly record struct PhysicalRigFrame(Vector3 Right,Vector3 Up,Vector3 Forward)
{
    public static PhysicalRigFrame Underground(float facing)
    {
        var sin=MathF.Sin(facing);var cos=MathF.Cos(facing);
        return new(new(cos,sin,0),Vector3.UnitZ,new(sin,-cos,0));
    }

    public static PhysicalRigFrame Surface(SpatialCoordinate position,SphereRegionShape sphere,int size,float facing)
    {
        var center=SpatialCoordinateMath.FromSegmentUnits(sphere.CenterX,sphere.CenterY,sphere.CenterZ,size);
        var delta=PhysicalSight.Difference(position,center,size);
        if(delta.LengthSquared()<1e-8f)return Underground(facing);
        var up=Vector3.Normalize(delta);
        var east=Vector3.Cross(Vector3.UnitZ,up);
        if(east.LengthSquared()<1e-8f)east=Vector3.UnitY;
        east=Vector3.Normalize(east);
        var north=Vector3.Cross(up,east);
        var forward=north*MathF.Cos(facing)+east*MathF.Sin(facing);
        return new(Vector3.Normalize(Vector3.Cross(up,forward)),up,forward);
    }

    public Vector3 ToRig(Vector3 world)=>new(Vector3.Dot(world,Right),Vector3.Dot(world,Up),Vector3.Dot(world,Forward));
    public Vector3 ToWorld(Vector3 rig)=>Right*rig.X+Up*rig.Y+Forward*rig.Z;
    public SpatialCoordinate Point(SpatialCoordinate center,int size,Vector3 rig,float scale)
    {
        var d=ToWorld(rig)*scale;
        return SpatialCoordinateMath.Translate(center,size,d.X,d.Y,d.Z);
    }
}
