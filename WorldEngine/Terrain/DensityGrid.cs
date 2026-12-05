using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Bounded, regular, metric sample lattice in a local tangent frame. Samples include all boundary planes.</summary>
public sealed class DensityGrid
{
    private readonly double[] _base;
    public LocalPlanetFrame Frame { get; }
    public Vector3D Min { get; }
    public int Cells { get; }
    public double Spacing { get; }
    public int Edge => Cells+1;
    public long BaseBytes => (long)_base.Length*sizeof(double);

    private DensityGrid(LocalPlanetFrame frame,Vector3D min,int cells,double spacing,double[] samples)
    {
        Frame=frame; Min=min; Cells=cells; Spacing=spacing; _base=samples;
    }

    internal static DensityGrid FromSamples(LocalPlanetFrame frame,Vector3D min,int cells,double spacing,double[] samples)
    {
        if(samples.Length!=checked((cells+1)*(cells+1)*(cells+1)))throw new ArgumentException("Invalid lattice length.");
        return new(frame,min,cells,spacing,samples);
    }

    public static DensityGrid Sample(LocalPlanetFrame frame,Vector3D min,int cells,double spacing,
        Func<MetricPosition,double> field,CancellationToken cancellation=default)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(field);
        if(cells<1||cells>64) throw new ArgumentOutOfRangeException(nameof(cells));
        if(!double.IsFinite(spacing)||spacing<=0) throw new ArgumentOutOfRangeException(nameof(spacing));
        int edge=cells+1;
        var result=new DensityGrid(frame,min,cells,spacing,new double[checked(edge*edge*edge)]);
        for(int z=0;z<edge;z++)
        for(int y=0;y<edge;y++)
        {
            cancellation.ThrowIfCancellationRequested();
            for(int x=0;x<edge;x++)
            {
                var value=field(frame.ToWorld(result.Position(x,y,z)));
                if(!double.IsFinite(value)) throw new InvalidOperationException("Non-finite density sample.");
                result._base[result.Index(x,y,z)]=value;
            }
        }
        return result;
    }

    public Vector3D Position(int x,int y,int z) => Min+new Vector3D(x*Spacing,y*Spacing,z*Spacing);
    public int Index(int x,int y,int z)
    {
        if((uint)x>=Edge||(uint)y>=Edge||(uint)z>=Edge) throw new ArgumentOutOfRangeException();
        return (z*Edge+y)*Edge+x;
    }

    /// <summary>Conservative shape bounds in the sample frame. The optional collar is
    /// reserved for the native height/volume transition, not an engine-wide edit limit.</summary>
    public bool ContainsEdit(Excavation edit,int collarCells=1)
    {
        ArgumentNullException.ThrowIfNull(edit);edit.Validate();
        if(collarCells<0||collarCells*2>=Cells)throw new ArgumentOutOfRangeException(nameof(collarCells));
        if(edit.Centre.FrameId!=Frame.Anchor.FrameId)return false;
        var basis=edit.Basis??new BrushBasis(new(1,0,0),new(0,1,0),new(0,0,1));
        var centre=Frame.ToLocal(edit.Centre);
        double Radius(Vector3D axis)=>edit.Shape switch
        {
            BrushKind.Sphere=>edit.Dimensions.X,
            BrushKind.Capsule=>edit.Dimensions.X+Math.Abs(Vector3D.Dot(axis,basis.Y))*edit.Dimensions.Y,
            BrushKind.Box=>Math.Abs(Vector3D.Dot(axis,basis.X))*edit.Dimensions.X+
                Math.Abs(Vector3D.Dot(axis,basis.Y))*edit.Dimensions.Y+
                Math.Abs(Vector3D.Dot(axis,basis.Z))*edit.Dimensions.Z,
            _=>throw new ArgumentOutOfRangeException(nameof(edit))
        };
        var margin=collarCells*Spacing;
        bool Fits(double p,double r,double min)=>p-r>=min+margin&&p+r<=min+Cells*Spacing-margin;
        return Fits(centre.X,Radius(Frame.East),Min.X)&&Fits(centre.Y,Radius(Frame.Up),Min.Y)&&
            Fits(centre.Z,Radius(Frame.North),Min.Z);
    }

    public double[] Evaluate(TerrainEditSnapshot edits,CancellationToken cancellation=default)
    {
        var values=(double[])_base.Clone();
        if(edits.Operations.Count==0) return values;
        for(int z=0;z<Edge;z++)
        for(int y=0;y<Edge;y++)
        {
            cancellation.ThrowIfCancellationRequested();
            for(int x=0;x<Edge;x++)
            {
                var i=Index(x,y,z);
                values[i]=edits.Apply(Frame.ToWorld(Position(x,y,z)),values[i]);
            }
        }
        return values;
    }
}
