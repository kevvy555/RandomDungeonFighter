using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace WorldEngine.Geology;

/// <summary>Derived visual/estimate sampling. Quantized radial column directions
/// share expensive pristine queries; exact Column/Sample remain authoritative.
/// A cache lives only for one CPU build.</summary>
public sealed class GeologyVisualSampler(PlanetGeologySampler geology,double radius,double spacing=8)
{
    private readonly Dictionary<(long,long,long),GeologyColumn> _columns=new();
    public GeologicalSample Sample(MetricPosition position)
    {
        var p=position.ToMetres();var projected=p.Normalize()*radius;
        var key=((long)Math.Round(projected.X/spacing),(long)Math.Round(projected.Y/spacing),(long)Math.Round(projected.Z/spacing));
        if(!_columns.TryGetValue(key,out var column))
        {
            var anchor=MetricPosition.FromMetres(position.FrameId!,new(key.Item1*spacing,key.Item2*spacing,key.Item3*spacing));
            column=geology.Column(anchor);
            if(_columns.Count>=4096)_columns.Clear();
            _columns.Add(key,column);
        }
        return column.SampleAtDepth(Math.Min(column.MaximumDepthMetres,column.OriginalSurfaceElevation-(p.Length()-radius)));
    }

    public string[] Faces(BodyVolumeChunk key,DensityMesh mesh,CancellationToken token)
    {
        var names=new string[mesh.Indices.Length/3];
        for(int i=0;i<names.Length;i++)
        {
            if(i%128==0)token.ThrowIfCancellationRequested();
            int j=i*3;
            var p=(mesh.Vertices[mesh.Indices[j]]+mesh.Vertices[mesh.Indices[j+1]]+mesh.Vertices[mesh.Indices[j+2]])/3;
            var world=key.Origin.Translate(p);
            var sample=Sample(world);
            var normal=mesh.Normals[mesh.Indices[j]];
            // Keep upward-facing original ground in the native biome material.
            names[i]=sample.OriginalDepthMetres<.65&&Vector3D.Dot(normal,world.ToMetres().Normalize())>.65
                ?"surface":sample.Material??"weathered_rock";
        }
        return names;
    }

    public IReadOnlyDictionary<string,double> EstimateRemoved(Excavation brush,TerrainEditSnapshot before,
        Func<MetricPosition,double> baseDensity,CancellationToken token)
    {
        var result=new Dictionary<string,double>(StringComparer.Ordinal);
        double r=brush.Dimensions.X;
        double h=brush.Dimensions.Y+(brush.Shape==BrushKind.Capsule?r:0);
        int nx=4,ny=Math.Clamp((int)Math.Ceiling(h*2/2),1,64);
        double dx=2*r/nx,dy=2*h/ny;
        var axes=brush.Basis!;
        for(int y=0;y<ny;y++)for(int z=0;z<nx;z++)for(int x=0;x<nx;x++)
        {
            token.ThrowIfCancellationRequested();
            var p=brush.Centre.Translate(axes.X*(-r+(x+.5)*dx)+axes.Y*(-h+(y+.5)*dy)+axes.Z*(-r+(z+.5)*dx));
            if(brush.Distance(p)>=0||before.Apply(p,baseDensity(p))>=0)continue;
            var material=Sample(p).Material??"unclassified";
            result[material]=result.GetValueOrDefault(material)+dx*dx*dy;
        }
        return result;
    }
}
