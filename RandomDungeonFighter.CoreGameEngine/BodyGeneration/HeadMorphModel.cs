using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct HeadParameters(float HeadSize,float NoseSize,float EyeSize)
{
    public static HeadParameters Neutral=>new(.5f,.5f,.5f);
    public float Scale=>.65f+.7f*HeadSize;
    public void Validate()
    {
        if(!Valid(HeadSize)||!Valid(NoseSize)||!Valid(EyeSize))throw new ArgumentOutOfRangeException(nameof(HeadSize));
    }
    private static bool Valid(float p)=>float.IsFinite(p)&&p>=0&&p<=1;
    // Explicit integer mixing rather than runtime-dependent Random implementations.
    public static HeadParameters FromSeed(int seed)
    {
        uint x=unchecked((uint)seed);
        float Next()
        {
            unchecked
            {
                x+=0x9e3779b9u;var h=x;
                h=(h^(h>>16))*0x85ebca6bu;h=(h^(h>>13))*0xc2b2ae35u;h^=h>>16;
                return (h>>8)/16777215f;
            }
        }
        return new(Next(),Next(),Next());
    }
}

public readonly record struct HeadLandmarks(float EyeSpacing,float EyeHeight,float EyeSurfaceDepth,
    float NoseHeight,float NoseRegionWidth,float NoseRegionHeight)
{
    public static HeadLandmarks Default=>new(.29f,.10f,.61f,-.08f,.19f,.32f);
    public void Validate()
    {
        if(!float.IsFinite(EyeSpacing)||EyeSpacing<.15f||EyeSpacing>.65f||
           !float.IsFinite(EyeHeight)||Math.Abs(EyeHeight)>.6f||
           !float.IsFinite(EyeSurfaceDepth)||EyeSurfaceDepth<.05f||EyeSurfaceDepth>1.5f||
           !float.IsFinite(NoseHeight)||Math.Abs(NoseHeight)>.65f||
           !float.IsFinite(NoseRegionWidth)||NoseRegionWidth<.08f||NoseRegionWidth>.4f||
           !float.IsFinite(NoseRegionHeight)||NoseRegionHeight<.12f||NoseRegionHeight>.55f)
            throw new ArgumentOutOfRangeException(nameof(HeadLandmarks));
    }
}

public readonly record struct EyePlacement(Vector3 Center,float Radius);

/// <summary>POC anatomical regions. A compact smooth falloff avoids hard edges
/// and a front-side gate prevents deformation of the back of the skull.</summary>
public sealed class HeadMorphModel
{
    public MorphMesh Source {get;}
    public MorphMesh Basis {get;}
    public HeadLandmarks Landmarks {get;}
    public bool Imported {get;}
    public MorphTarget Nose {get;}
    public MorphTarget Eyes {get;}

    public HeadMorphModel(MorphMesh source,HeadLandmarks landmarks,bool imported=false)
    {
        ArgumentNullException.ThrowIfNull(source);landmarks.Validate();
        Source=source;Landmarks=landmarks;Imported=imported;
        var low=source.Vertices.Select(p=>p+NoseOffset(p,0)+EyeOffset(p,0)).ToArray();
        Basis=new MorphMesh(low,source.Indices,source.Uvs);
        Nose=MorphTarget.Between("NoseSize",low,source.Vertices.Select(p=>p+NoseOffset(p,1)+EyeOffset(p,0)).ToArray());
        Eyes=MorphTarget.Between("EyeSize",low,source.Vertices.Select(p=>p+NoseOffset(p,0)+EyeOffset(p,1)).ToArray());
    }

    public Vector3[] Blend(HeadParameters p)
    {
        p.Validate();
        return MorphTarget.Blend(Basis,[(Nose,p.NoseSize),(Eyes,p.EyeSize)]);
    }

    public Vector3[] Direct(HeadParameters p)
    {
        p.Validate();
        return Source.Vertices.Select(v=>v+Vector3.Lerp(NoseOffset(v,0),NoseOffset(v,1),p.NoseSize)
            +Vector3.Lerp(EyeOffset(v,0),EyeOffset(v,1),p.EyeSize)).ToArray();
    }

    private static float Region(Vector3 p,float x,float y,float rx,float ry)
    {
        if(p.Z<=0)return 0;
        var u=(p.X-x)/rx;var v=(p.Y-y)/ry;
        var t=Math.Clamp(1-u*u-v*v,0,1);
        var front=Math.Clamp(p.Z/.25f,0,1);
        return t*t*(3-2*t)*front;
    }

    private Vector3 NoseOffset(Vector3 p,float weight)
    {
        var w=Region(p,0,Landmarks.NoseHeight,Landmarks.NoseRegionWidth,Landmarks.NoseRegionHeight);
        if(Imported)
            return new Vector3(p.X*.4f, (p.Y-Landmarks.NoseHeight)*.25f,.23f)*((weight-.5f)*w);
        return new Vector3(p.X*.2f*weight,0,(.10f+.23f*weight))*w;
    }

    private Vector3 EyeOffset(Vector3 p,float weight)
    {
        var x=Landmarks.EyeSpacing*(p.X<0?-1:1);
        var radius=.13f+.09f*weight;
        var w=Region(p,x,Landmarks.EyeHeight,radius*1.45f,radius*1.25f);
        // Imported head already has sculpted sockets; at neutral use the original shape.
        if(Imported)
        {
            // Use a fixed influence mask so neutral is exactly the imported mesh.
            w=Region(p,x,Landmarks.EyeHeight,.29f,.24f);
            return new Vector3(p.X-x,p.Y-Landmarks.EyeHeight,-.12f)*((weight-.5f)*w);
        }
        return new Vector3(0,0,-radius*.72f*w);
    }

    public EyePlacement Eye(HeadParameters p,int side)
    {
        p.Validate();
        if(side is not (-1 or 1))throw new ArgumentOutOfRangeException(nameof(side));
        var radius=.13f+.09f*p.EyeSize;
        // SurfaceDepth is a configurable front-surface landmark, not a fixed world position.
        var center=new Vector3(side*Landmarks.EyeSpacing,Landmarks.EyeHeight,
            Landmarks.EyeSurfaceDepth-radius*.53f);
        return new(center,radius);
    }

    public (double Milliseconds,long Bytes,float Checksum) Benchmark(int count,int seed)
    {
        if(count<1||count>1000)throw new ArgumentOutOfRangeException(nameof(count));
        var before=GC.GetAllocatedBytesForCurrentThread();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        float checksum=0;
        for(var i=0;i<count;i++)
        {
            var vertices=Blend(HeadParameters.FromSeed(unchecked(seed+i)));
            var normals=Basis.Normals(vertices);
            checksum+=vertices[i%vertices.Length].Z+normals[i%normals.Length].Y;
        }
        return (timer.Elapsed.TotalMilliseconds,GC.GetAllocatedBytesForCurrentThread()-before,checksum);
    }
}
