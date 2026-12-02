using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Allows a deliberate turn inside a narrow face-connected shaft.
/// Alignment consumes the same movement budget and never bypasses obstruction.</summary>
internal sealed class PhysicalConnectorMotion(WorldVolumeQueries world,TerrainMotionSolver clearance)
{
    private readonly TerrainMotionSolver _rock=new(world);

    public SpatialCoordinate AlignForTurn(SpatialCoordinate position,Vector3 intent,float distance,float radius)
        =>AlignForTurn(position,intent,distance,new PhysicalClearanceShape(radius));

    public SpatialCoordinate AlignForTurn(SpatialCoordinate position,Vector3 intent,float distance,PhysicalClearanceShape shape)
    {
        if(distance<=0||intent.LengthSquared()<.00001f)return position;
        var cell=VoxelAddress.FromPosition(position,world.SegmentSize);
        // Ordinary room motion and direction-aware stair walking are separate.
        if(world.GetTileType(cell) is not (VoxelTileType.Shaft or VoxelTileType.JunctionEntrance))
            return position;
        var axis=DominantAxis(intent);
        if(Vector3.Dot(Vector3.Normalize(intent),axis)<.95f)return position;
        var target=cell.Offset((int)axis.X,(int)axis.Y,(int)axis.Z,world.SegmentSize);
        if(world.GetKind(target)==SegmentTileKind.Rock)return position;

        // Only terrain can justify alignment. A door or creature on an
        // otherwise clear path must not cause an automatic side-step.
        var toward=PhysicalSight.Difference(target.Center,position,world.SegmentSize);
        var advance=axis*Vector3.Dot(toward,axis);
        var swept=shape.Sweep(_rock,position,advance,false);
        if(PhysicalSight.Difference(swept,position,world.SegmentSize).Length()>=advance.Length()-.001f)
            return position;

        var center=PhysicalSight.Difference(cell.Center,position,world.SegmentSize);
        var lateral=center-axis*Vector3.Dot(center,axis);
        var length=lateral.Length();
        if(length<.001f)return position;
        // Confirm the complete lateral alignment and subsequent face crossing
        // are physically possible before spending any movement on the turn.
        var aligned=shape.Sweep(clearance,position,lateral,false);
        if((PhysicalSight.Difference(aligned,position,world.SegmentSize)-lateral).LengthSquared()>.000001f)
            return position;
        var forward=PhysicalSight.Difference(target.Center,aligned,world.SegmentSize);
        var end=shape.Sweep(clearance,aligned,forward,false);
        if(PhysicalSight.Difference(end,target.Center,world.SegmentSize).LengthSquared()>.000001f)
            return position;
        return shape.Sweep(clearance,position,lateral*(Math.Min(distance,length)/length),false);
    }

    private static Vector3 DominantAxis(Vector3 intent)
    {
        var x=Math.Abs(intent.X);var y=Math.Abs(intent.Y);var z=Math.Abs(intent.Z);
        if(x>=y&&x>=z)return Vector3.UnitX*Math.Sign(intent.X);
        return y>=z?Vector3.UnitY*Math.Sign(intent.Y):Vector3.UnitZ*Math.Sign(intent.Z);
    }
}
