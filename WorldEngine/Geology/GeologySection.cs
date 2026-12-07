using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using WorldEngine.Spatial;

namespace WorldEngine.Geology;

/// <summary>Bounded, pristine section sample; sampled vertical columns are
/// retained so slicing/orbiting requires no new geological generation.
/// All depths use the original radial datum.</summary>
public sealed class GeologySection
{
    public const int Resolution=16;
    public double Width {get;}
    public double Depth {get;}
    public double DatumElevation {get;}
    public double Radius {get;}
    public string PlanetId {get;}
    public GeologyColumn Centre {get;}
    public CubeSphereSurfaceAddress Address {get;}
    private readonly GeologyColumn[,] _columns;
    private GeologySection(double width,double depth,double radius,MetricPosition origin,
        GeologyColumn centre,GeologyColumn[,] columns)
    {
        Width=width;Depth=depth;Radius=radius;DatumElevation=centre.OriginalSurfaceElevation;
        PlanetId=origin.FrameId!;Centre=centre;Address=PlanetCoordinates.ToSurface(origin,radius);_columns=columns;
    }
    public GeologyColumn At(int x,int z)=>_columns[x,z];
    public double Step=>Width/Resolution;
    public double BottomElevation=>Math.Max(-Radius,DatumElevation-Depth);
    public static GeologySection Build(PlanetGeologySampler sampler,MetricPosition origin,double radius,
        double width,double depth,CancellationToken token,Action<int,int>? progress=null)
        =>Build(sampler.Column,origin,radius,width,depth,token,progress);
    public static GeologySection Build(Func<MetricPosition,GeologyColumn> sample,MetricPosition origin,double radius,
        double width,double depth,CancellationToken token,Action<int,int>? progress=null)
    {
        if(!double.IsFinite(width)||!double.IsFinite(depth)||width<10||width>5000||depth<1||depth>5000)
            throw new ArgumentOutOfRangeException(nameof(width));
        token.ThrowIfCancellationRequested();
        var centre=sample(origin);
        var address=PlanetCoordinates.ToSurface(origin,radius) with {ElevationMeters=0};
        var frame=new LocalPlanetFrame(origin.FrameId!,radius,address);
        var columns=new GeologyColumn[Resolution,Resolution];
        for(int z=0;z<Resolution;z++)for(int x=0;x<Resolution;x++)
        {
            token.ThrowIfCancellationRequested();
            var local=new Vector3D((x+.5)*width/Resolution-width*.5,0,(z+.5)*width/Resolution-width*.5);
            columns[x,z]=sample(frame.ToWorld(local));
            progress?.Invoke(z*Resolution+x+1,Resolution*Resolution);
        }
        return new(width,depth,radius,origin,centre,columns);
    }
}
