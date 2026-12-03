using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct ArachnidFaceMorph(float EyeSize,float EyeSpacing,float EyeHeight,
    float FangLength,float FangThickness,float FangCurvature,float PedipalpLength,float PedipalpThickness)
{
    public static ArachnidFaceMorph Neutral=>new(.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f);
    public void Validate()=>LowerBodyMorphRange.Validate(EyeSize,EyeSpacing,EyeHeight,FangLength,
        FangThickness,FangCurvature,PedipalpLength,PedipalpThickness);
}

public sealed record ArachnidParameters(CreatureTopology Topology,ArachnidBodyMorph Body,
    ArachnidLegMorph Left,ArachnidLegMorph Right,ArachnidFaceMorph Face)
{
    public static ArachnidParameters Neutral=>new(CreatureTopology.Arachnid,ArachnidBodyMorph.Neutral,
        ArachnidLegMorph.Neutral,ArachnidLegMorph.Neutral,ArachnidFaceMorph.Neutral);
}

public sealed record ArachnidChain(int Pair,int Side,string Name,IReadOnlyList<int> Bones);
public sealed record ArachnidGeometry(CreatureGeometry Geometry,IReadOnlyList<ArachnidChain> Chains,
    CreatureTopology Topology)
{
    public IReadOnlyList<ArachnidFaceAnchor> FaceAnchors {get;init;}=[];
}

public sealed record ArachnidFaceAnchor(string Name,int CarapaceVertex,IReadOnlyList<int> Sections,IReadOnlyList<int> Bones);

/// <summary>Shared section assembly for arbitrary appendage counts.</summary>
internal sealed class CreatureAssembly
{
    internal List<IndexedBodyBone> Bones {get;}=[];
    internal List<IndexedBodySection> Sections {get;}=[];
    internal List<IndexedBodySeam> Seams {get;}=[];

    internal int Bone(string name,int? parent,Vector3 pivot)
    {
        var id=Bones.Count;Bones.Add(new(id,parent,pivot,name));return id;
    }

    internal int Section(string name,MorphMesh mesh,BodySkinWeight[] weights)
    {
        var id=Sections.Count;
        Sections.Add(new(id,name,mesh,Array.AsReadOnly(mesh.Normals(mesh.Vertices)),Array.AsReadOnly(weights)));
        return id;
    }

    internal int Rigid(string name,MorphMesh mesh,int bone)
        =>Section(name,mesh,Enumerable.Repeat(BodySkinWeight.Rigid(bone),mesh.Vertices.Count).ToArray());

    internal void Join(int a,IReadOnlyList<int> ai,int b,IReadOnlyList<int> bi)=>Seams.Add(new(a,ai,b,bi));

    internal int[] Append(string name,ArticulatedAppendage chain,IReadOnlyList<string> names,
        int parent,int? attachSection=null,IReadOnlyList<int>? attachBoundary=null,BodySkinWeight? rootWeight=null)
    {
        var bones=new int[chain.Segments.Count];
        for(var i=0;i<bones.Length;i++)
            bones[i]=Bone(name+"_"+names[i],i==0?parent:bones[i-1],chain.Pivots[i]);
        int? previous=attachSection;var boundary=attachBoundary;
        for(var i=0;i<bones.Length;i++)
        {
            var part=chain.Segments[i];var rigid=BodySkinWeight.Rigid(bones[i]);
            var first=i==0?(rootWeight??BodySkinWeight.Rigid(parent)):BodySkinWeight.Blend(BodySkinWeight.Rigid(bones[i-1]),rigid,.5f);
            var last=i==bones.Length-1?rigid:BodySkinWeight.Blend(rigid,BodySkinWeight.Rigid(bones[i+1]),.5f);
            var weights=Enumerable.Repeat(rigid,part.Mesh.Vertices.Count).ToArray();
            foreach(var v in part.Start)weights[v]=first;
            foreach(var v in part.End)weights[v]=last;
            var section=Section(name+"_"+names[i],part.Mesh,weights);
            if(previous is { } prev&&boundary is not null)Join(prev,boundary,section,part.Start);
            previous=section;boundary=part.End;
        }
        return bones;
    }

    internal CreatureGeometry Build()=>new(new IndexedBodySkeleton(Bones),Sections,Seams);
}

public static class ArachnidModel
{
    public static ArachnidGeometry Generate(ArachnidParameters p)
    {
        ArgumentNullException.ThrowIfNull(p);p.Topology.Validate();p.Body.Validate();p.Left.Validate();p.Right.Validate();p.Face.Validate();
        var body=ArachnidBodyMeshGenerator.Create(p.Topology,p.Body);
        var a=new CreatureAssembly();var chains=new List<ArachnidChain>();
        var root=a.Bone("Root",null,new(0,.5f,0));
        var abdomen=a.Bone("Abdomen",root,BodyBoundaryLoft.Center(BodyBoundaryLoft.Boundary(body.Pedicel.Mesh,body.Pedicel.End)));
        var carapace=a.Rigid("Carapace",body.Carapace,root);
        var pw=Enumerable.Repeat(BodySkinWeight.Rigid(root),body.Pedicel.Mesh.Vertices.Count).ToArray();
        foreach(var v in body.Pedicel.End)pw[v]=BodySkinWeight.Rigid(abdomen);
        var n=body.Pedicel.Start.Count;
        for(var i=n;i<2*n;i++)pw[i]=BodySkinWeight.Blend(BodySkinWeight.Rigid(root),BodySkinWeight.Rigid(abdomen),.5f);
        var pedicel=a.Section("Pedicel",body.Pedicel.Mesh,pw);
        var ab=a.Rigid("Abdomen",body.Abdomen.Mesh,abdomen);
        a.Join(carapace,body.RearBoundary,pedicel,body.Pedicel.Start);
        a.Join(pedicel,body.Pedicel.End,ab,body.Abdomen.Start);
        foreach(var socket in body.Sockets)
        {
            var name=(socket.Side>0?"Left":"Right")+"Leg"+(socket.Pair+1);
            var chain=ArachnidLegMeshGenerator.Create(body,socket,p.Topology.LegPairs,socket.Side>0?p.Left:p.Right);
            var bones=a.Append(name,chain,ArachnidLegMeshGenerator.SegmentNames,root,carapace,socket.Boundary);
            chains.Add(new(socket.Pair,socket.Side,name,bones));
        }
        var anchors=new List<ArachnidFaceAnchor>();
        ArachnidFaceGenerator.Add(a,body,p,root,chains,anchors);
        return new(a.Build(),chains.AsReadOnly(),p.Topology){FaceAnchors=anchors.AsReadOnly()};
    }
}
