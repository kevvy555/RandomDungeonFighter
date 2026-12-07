using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Body-fixed 16 m cubes. Signed chunk keys are independent of render/tangent frames
/// and use the exact 1024 m canonical segment subdivision. No allocation for unedited space.</summary>
public readonly record struct BodyVolumeChunk(string PlanetId,long X,long Y,long Z)
{
    public const int Cells=16;
    public const int Metres=16;
    private const int PerSegment=64;
    public static BodyVolumeChunk At(MetricPosition position)
    {
        if(!position.IsPlaced)throw new ArgumentException("Unplaced position.");
        static long Axis(long segment,double offset)=>checked(segment*PerSegment+(long)Math.Floor(offset/Metres));
        return new(position.FrameId!,Axis(position.SegmentX,position.Offset.X),Axis(position.SegmentY,position.Offset.Y),Axis(position.SegmentZ,position.Offset.Z));
    }
    public MetricPosition Origin
    {
        get
        {
            static (long Segment,double Offset) Split(long value)
            {
                long q=value/PerSegment,r=value%PerSegment;
                if(r<0){q--;r+=PerSegment;}
                return (q,r*Metres);
            }
            var x=Split(X);var y=Split(Y);var z=Split(Z);
            return new(PlanetId,x.Segment,y.Segment,z.Segment,new(x.Offset,y.Offset,z.Offset));
        }
    }
    public BodyVolumeChunk Offset(int x,int y,int z)=>new(PlanetId,checked(X+x),checked(Y+y),checked(Z+z));
    public MetricPosition Sample(int x,int y,int z)=>Origin.Translate(new(x,y,z));

    /// <summary>Conservative operation bounds with one extra sample for interpolation/gradient influence.</summary>
    public static IEnumerable<BodyVolumeChunk> Affected(Excavation edit)
    {
        edit.Validate();
        var radius=new Vector3D(edit.ProjectedRadius(new(1,0,0))+2,edit.ProjectedRadius(new(0,1,0))+2,edit.ProjectedRadius(new(0,0,1))+2);
        var lo=At(edit.Centre.Translate(radius*-1));var hi=At(edit.Centre.Translate(radius));
        for(long z=lo.Z;;z++)
        {
            for(long y=lo.Y;;y++)
            {
                for(long x=lo.X;;x++)
                {
                    var key=new BodyVolumeChunk(lo.PlanetId,x,y,z);
                    // Conservative circumsphere including the two metre narrow band.
                    // Avoid indexing a whole diagonal shaft's enclosing box.
                    if(edit.Distance(key.Sample(8,8,8))<=Math.Sqrt(3)*8+2)yield return key;
                    if(x==hi.X)break;
                }
                if(y==hi.Y)break;
            }
            if(z==hi.Z)break;
        }
    }
}
