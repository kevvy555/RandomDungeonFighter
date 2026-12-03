using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Independent torso mesh in metre-scale rest coordinates. The
/// boundary indices retain their order for subsequent neck/arm stitching.</summary>
public sealed record TorsoMesh(MorphMesh Mesh, IReadOnlyList<int> Neck,
    IReadOnlyList<int> LeftShoulder, IReadOnlyList<int> RightShoulder)
{
    /// <summary>Ordered open lower boundary, empty for the legacy capped torso.</summary>
    public IReadOnlyList<int> Waist {get;init;}=Array.Empty<int>();
}

/// <summary>Neutral clay torso with actual open attachment sockets instead of
/// overlapping closed primitives. This visual profile does not replace the
/// canonical gameplay collision or injury geometry.</summary>
public static class TorsoMeshGenerator
{
    private const int Rows=40;
    private const int Sectors=64;
    private const int ShoulderBottom=26;
    private const int ShoulderTop=34;
    private const int ShoulderHalfSpan=4;
    private const int LeftSector=16;
    private const int RightSector=48;
    private const float Height=.60f;

    private static readonly (float Y,float Width,float Depth)[] Profile=
    [
        (0,.15f,.085f),(.09f,.175f,.10f),(.28f,.135f,.085f),
        (.46f,.155f,.10f),(.68f,.195f,.115f),(.82f,.215f,.105f),
        (.88f,.205f,.095f),(1,.065f,.055f)
    ];

    public static TorsoMesh Create()=>Create(false);

    /// <summary>Full-body generation opts into an open waist for an exact pelvis seam.</summary>
    public static TorsoMesh Create(bool openWaist)
    {
        var vertices=new List<Vector3>();
        var indices=new List<int>();
        for(var row=0;row<=Rows;row++)
        {
            var t=row/(float)Rows;
            var (width,depth)=Dimensions(t);
            for(var sector=0;sector<Sectors;sector++)
            {
                var angle=MathF.Tau*sector/Sectors;
                var x=width*MathF.Sin(angle);
                var forward=MathF.Cos(angle);
                // Subtle bilateral pectoral volume, falling away from the
                // upper attachment boundaries and front midline.
                var chest=.012f*MathF.Exp(-MathF.Pow((t-.72f)/.12f,2))
                    *MathF.Exp(-MathF.Pow((MathF.Abs(x)-.10f)/.065f,2))
                    *MathF.Max(0,forward);
                vertices.Add(new Vector3(x,t*Height,depth*forward+chest));
            }
        }

        int Index(int row,int sector)=>row*Sectors+sector%Sectors;
        for(var row=0;row<Rows;row++)
        for(var sector=0;sector<Sectors;sector++)
        {
            if(IsShoulderOpening(row,sector))continue;
            var a=Index(row,sector);var b=Index(row,sector+1);
            var c=Index(row+1,sector);var d=Index(row+1,sector+1);
            indices.AddRange([a,c,b,b,c,d]); // clockwise, outward
        }
        if(!openWaist)
        {
            var bottom=vertices.Count;
            vertices.Add(Vector3.Zero);
            for(var sector=0;sector<Sectors;sector++)
                indices.AddRange([bottom,Index(0,sector),Index(0,sector+1)]);
        }

        // Remove unused vertices strictly inside the cutouts; all remaining
        // vertices participate in triangles and preserve deterministic order.
        var used=indices.ToHashSet();
        var remap=new int[vertices.Count];
        var compact=new List<Vector3>(used.Count);
        for(var i=0;i<vertices.Count;i++)
        {
            if(!used.Contains(i)){remap[i]=-1;continue;}
            remap[i]=compact.Count;compact.Add(vertices[i]);
        }
        IReadOnlyList<int> Remap(IEnumerable<int> values)
            =>Array.AsReadOnly(values.Select(i=>remap[i]).ToArray());
        return new TorsoMesh(new MorphMesh(compact,indices.Select(i=>remap[i])),
            Remap(Enumerable.Range(0,Sectors).Select(s=>Index(Rows,s))),
            Remap(Socket(LeftSector)),Remap(Socket(RightSector)))
        {
            Waist=openWaist?Remap(Enumerable.Range(0,Sectors).Select(s=>Index(0,s))):Array.Empty<int>()
        };

        IEnumerable<int> Socket(int centre)
        {
            var lo=centre-ShoulderHalfSpan;var hi=centre+ShoulderHalfSpan;
            for(var s=lo;s<hi;s++)yield return Index(ShoulderBottom,s);
            for(var r=ShoulderBottom;r<ShoulderTop;r++)yield return Index(r,hi);
            for(var s=hi;s>lo;s--)yield return Index(ShoulderTop,s);
            for(var r=ShoulderTop;r>ShoulderBottom;r--)yield return Index(r,lo);
        }
    }

    private static bool IsShoulderOpening(int row,int sector)
        =>row>=ShoulderBottom&&row<ShoulderTop&&
          (sector>=LeftSector-ShoulderHalfSpan&&sector<LeftSector+ShoulderHalfSpan||
           sector>=RightSector-ShoulderHalfSpan&&sector<RightSector+ShoulderHalfSpan);

    private static (float Width,float Depth) Dimensions(float t)
    {
        for(var i=1;i<Profile.Length;i++)
        {
            var a=Profile[i-1];var b=Profile[i];
            if(t>b.Y)continue;
            var u=(t-a.Y)/(b.Y-a.Y);
            u=u*u*(3-2*u);
            return (a.Width+(b.Width-a.Width)*u,a.Depth+(b.Depth-a.Depth)*u);
        }
        return (Profile[^1].Width,Profile[^1].Depth);
    }
}
