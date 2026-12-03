using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct ArachnidBodyMorph(float CarapaceLength,float CarapaceWidth,float CarapaceHeight,
    float AbdomenLength,float AbdomenWidth,float AbdomenHeight,float AbdomenRoundness,float LegSpacing)
{
    public static ArachnidBodyMorph Neutral=>new(.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f);
    public void Validate()=>LowerBodyMorphRange.Validate(CarapaceLength,CarapaceWidth,CarapaceHeight,
        AbdomenLength,AbdomenWidth,AbdomenHeight,AbdomenRoundness,LegSpacing);
}

public sealed record ArachnidLegSocket(int Pair,int Side,IReadOnlyList<int> Boundary,Vector3 Pivot);
public sealed record ArachnidBodyMesh(MorphMesh Carapace,IReadOnlyList<int> RearBoundary,
    IReadOnlyList<ArachnidLegSocket> Sockets,BodySectionMesh Pedicel,BodySectionMesh Abdomen);

/// <summary>Horizontal, two-part spider body with real paired walking-leg
/// openings. Reuses the existing indexed loft and exact seam contracts.</summary>
public static class ArachnidBodyMeshGenerator
{
    private const int Sectors=32;

    public static ArachnidBodyMesh Create(CreatureTopology topology,ArachnidBodyMorph p)
    {
        topology.Validate();p.Validate();
        if(topology.Plan!=RandomDungeonFighter.CoreGameEngine.Physical.BodyPlan.Spider)throw new ArgumentException("Arachnid topology required.");
        var length=.38f*Scale(p.CarapaceLength,.35f);
        var width=.17f*Scale(p.CarapaceWidth,.30f);
        var height=.115f*Scale(p.CarapaceHeight,.35f);
        var centre=new Vector3(0,.50f,0);
        var (carapace,rear,sockets)=Carapace(topology.LegPairs,p.LegSpacing,centre,length,width,height);
        var abdomenLength=.50f*Scale(p.AbdomenLength,.40f);
        var abdomenWidth=.24f*Scale(p.AbdomenWidth,.35f);
        var abdomenHeight=.20f*Scale(p.AbdomenHeight,.35f);
        var rearPoints=BodyBoundaryLoft.Boundary(carapace,rear);
        var back=BodyBoundaryLoft.Center(rearPoints);
        var front=back-new Vector3(0,0,.075f);
        var abdomen=Abdomen(front,abdomenLength,abdomenWidth,abdomenHeight,p.AbdomenRoundness);
        var frontPoints=BodyBoundaryLoft.Boundary(abdomen.Mesh,abdomen.Start);
        var middle=rearPoints.Zip(frontPoints,(a,b)=>Vector3.Lerp(a,b,.5f)).ToArray();
        var pedicel=BodyBoundaryLoft.Build(new[]{rearPoints,middle,frontPoints});
        return new(carapace,rear,sockets,pedicel,abdomen);
    }

    private static (MorphMesh Mesh,IReadOnlyList<int> Rear,IReadOnlyList<ArachnidLegSocket> Sockets)
        Carapace(int pairs,float spacing,Vector3 centre,float length,float width,float height)
    {
        var rows=4*pairs+4;
        var rings=new List<BodyMeshRing>();
        for(var row=0;row<=rows;row++)
        {
            var t=row/(float)rows;
            // Change longitudinal spacing without changing angular topology.
            var spread=Scale(spacing,.20f);
            var longitudinal=t+(spread-1)*MathF.Sin(MathF.Tau*t)/(-MathF.Tau);
            var profile=MathF.Pow(Math.Max(0,MathF.Sin(MathF.PI*t)),.65f);
            var w=.024f+(width-.024f)*profile;
            var h=.021f+(height-.021f)*profile;
            rings.Add(new(centre+Vector3.UnitZ*((longitudinal-.5f)*length),
                Vector3.UnitX*w,Vector3.UnitY*h));
        }
        var shell=BodySectionLoft.Build(rings,Sectors,capEnd:true);
        var openings=new List<(int Pair,int Side,int Row,int Sector)>();
        for(var pair=0;pair<pairs;pair++)
        {
            var row=4*pair+4;
            openings.Add((pair,1,row,Sectors/4));
            openings.Add((pair,-1,row,3*Sectors/4));
        }
        var indices=new List<int>();
        for(var row=0;row<rows;row++)
        for(var sector=0;sector<Sectors;sector++)
        {
            if(openings.Any(o=>row>=o.Row-1&&row<o.Row+1&&sector>=o.Sector-2&&sector<o.Sector+2))continue;
            var start=(row*Sectors+sector)*6;
            for(var j=0;j<6;j++)indices.Add(shell.Mesh.Indices[start+j]);
        }
        indices.AddRange(shell.Mesh.Indices.Skip(rows*Sectors*6));
        var used=indices.ToHashSet();var vertices=new List<Vector3>(used.Count);
        var remap=new int[shell.Mesh.Vertices.Count];
        for(var i=0;i<remap.Length;i++)
        {
            remap[i]=-1;
            if(!used.Contains(i))continue;
            remap[i]=vertices.Count;vertices.Add(shell.Mesh.Vertices[i]);
        }
        var mesh=new MorphMesh(vertices,indices.Select(i=>remap[i]));
        IReadOnlyList<int> Map(IEnumerable<int> ids)=>Array.AsReadOnly(ids.Select(i=>remap[i]).ToArray());
        var sockets=openings.Select(o=>
        {
            var boundary=Map(Socket(o.Row,o.Sector));
            return new ArachnidLegSocket(o.Pair,o.Side,boundary,BodyBoundaryLoft.Center(BodyBoundaryLoft.Boundary(mesh,boundary)));
        }).ToArray();
        return (mesh,Map(shell.Start),Array.AsReadOnly(sockets));
    }

    private static IEnumerable<int> Socket(int row,int sector)
    {
        var bottom=row-1;var top=row+1;var lo=sector-2;var hi=sector+2;
        for(var s=lo;s<hi;s++)yield return bottom*Sectors+s;
        for(var r=bottom;r<top;r++)yield return r*Sectors+hi;
        for(var s=hi;s>lo;s--)yield return top*Sectors+s;
        for(var r=top;r>bottom;r--)yield return r*Sectors+lo;
    }

    private static BodySectionMesh Abdomen(Vector3 front,float length,float width,float height,float roundness)
    {
        var rings=new List<BodyMeshRing>();
        for(var row=0;row<=24;row++)
        {
            var t=row/24f;
            var profile=MathF.Pow(Math.Max(0,MathF.Sin(MathF.PI*t)),.55f+.55f*roundness);
            rings.Add(new(front-Vector3.UnitZ*(length*t),
                Vector3.UnitX*(.024f+(width-.024f)*profile),
                Vector3.UnitY*(.021f+(height-.021f)*profile)));
        }
        return BodySectionLoft.Build(rings,Sectors,capEnd:true);
    }

    private static float Scale(float value,float range)=>LowerBodyMorphRange.Scale(value,range);
}
