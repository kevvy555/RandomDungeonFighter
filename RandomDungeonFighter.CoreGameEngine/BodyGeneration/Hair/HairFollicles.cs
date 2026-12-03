using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

public readonly record struct HairRoot(int Triangle,Vector3 Barycentric,float Length,HairRegion Region,
    float CurlPhase,float Shade,float Width)
{
    public Vector3 Position(MorphMesh mesh,IReadOnlyList<Vector3> vertices)
    {
        var t=Triangle*3;
        return vertices[mesh.Indices[t]]*Barycentric.X+vertices[mesh.Indices[t+1]]*Barycentric.Y+
            vertices[mesh.Indices[t+2]]*Barycentric.Z;
    }
    public Vector3 Normal(MorphMesh mesh,IReadOnlyList<Vector3> normals)
    {
        var n=Position(mesh,normals);
        return n.LengthSquared()>1e-10f?Vector3.Normalize(n):Vector3.UnitY;
    }
}

/// <summary>Reusable area CDF on reference topology. Deterministic rejection sampling
/// preserves regional density; LOD thins the same candidate stream.</summary>
public sealed class HairFollicles
{
    private readonly MorphMesh _source;
    private readonly double[] _areas;
    public HairFollicles(MorphMesh source)
    {
        _source=source;
        _areas=new double[source.TriangleCount];
        double total=0;
        for(var i=0;i<_areas.Length;i++)
        {
            var a=source.Vertices[source.Indices[i*3]];
            var b=source.Vertices[source.Indices[i*3+1]];
            var c=source.Vertices[source.Indices[i*3+2]];
            total+=Vector3.Cross(b-a,c-a).Length()*.5;
            _areas[i]=total;
        }
        if(total<=0||!double.IsFinite(total))throw new ArgumentException("Hair surface has no usable area.");
    }

    public HairRoot[] Generate(HeadLandmarks landmarks,HairSettings settings,HairDetail detail)
    {
        landmarks.Validate();
        if(settings.Regions.All(g=>g.Density==0||g.Length==0))return [];
        return GenerateSurface(settings.Seed,detail,(_,p)=>HairMasks.Sample(p,landmarks,settings),1);
    }

    public HairRoot[] GenerateSurface(int seed,HairDetail detail,
        Func<int,Vector3,(float Density,float Length,HairRegion Region)> sampleSurface,float lengthScale)
    {
        ArgumentNullException.ThrowIfNull(sampleSurface);
        if(!float.IsFinite(lengthScale)||lengthScale<=0)throw new ArgumentOutOfRangeException(nameof(lengthScale));
        var (budget,_)=HairSettings.Budget(detail);
        var rng=new HairRandom(unchecked((uint)seed));
        var roots=new List<HairRoot>(budget);
        // Fixed reference candidate stream scaled to support sparse coverage.
        // The acceptance count is proportional to covered area and density;
        // never refill until full, which would erase density differences.
        const int candidates=1400;
        for(var i=0;i<candidates&&roots.Count<budget;i++)
        {
            var pick=rng.Next()*_areas[^1];
            var t=Array.BinarySearch(_areas,pick);
            if(t<0)t=~t;
            t=Math.Min(t,_areas.Length-1);
            var u=MathF.Sqrt(rng.Next());var v=rng.Next();
            var b=new Vector3(1-u,u*(1-v),u*v);
            var root=new HairRoot(t,b,0,HairRegion.FullHead,rng.Next()*MathF.Tau,rng.Next(),rng.Next());
            var sample=sampleSurface(t,root.Position(_source,_source.Vertices));
            var accept=rng.Next();
            // Uniform deterministic thinning by LOD, so narrow regions survive.
            var lod=rng.Next();
            if(accept>=sample.Density||lod>=budget/500f)continue;
            if(sample.Length<=0)continue;
            var length=(.025f+sample.Length*1.20f)*(.78f+.44f*root.Width)*lengthScale;
            roots.Add(root with {Length=length,Region=sample.Region});
        }
        return roots.ToArray();
    }
}
