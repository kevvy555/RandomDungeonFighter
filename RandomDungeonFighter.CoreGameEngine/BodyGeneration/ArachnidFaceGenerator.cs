using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

internal static class ArachnidFaceGenerator
{
    internal static void Add(CreatureAssembly a,ArachnidBodyMesh body,ArachnidParameters p,int root,List<ArachnidChain> chains,List<ArachnidFaceAnchor> anchors)
    {
        var front=body.Carapace.Vertices.Max(v=>v.Z);
        var width=body.Carapace.Vertices.Max(v=>v.X);
        var height=body.Carapace.Vertices.Max(v=>v.Y)-.5f;
        var f=p.Face;
        for(var i=0;i<p.Topology.EyeCount/2;i++)
        foreach(var side in new[]{1,-1})
        {
            var t=i/3f;
            var x=side*(.025f+.065f*t)*width/.17f*Scale(f.EyeSpacing,.35f);
            var y=.5f+height*(.32f+.40f*f.EyeHeight+.12f*t);
            var z=front-.07f-.055f*t;
            // Snap to the actual morphed carapace (not the neutral head).
            var target=new Vector3(x,y,z);
            var vertex=Nearest(target);var nearest=body.Carapace.Vertices[vertex];
            var normal=Vector3.Normalize(nearest-new Vector3(0,.5f,front-.10f));
            var radius=(i==0?.020f:.013f)*Scale(f.EyeSize,.42f);
            var name="Eye_"+(side>0?"L":"R")+(i+1);
            var section=a.Rigid(name,Oval(nearest+normal*radius*.45f,radius),root);
            anchors.Add(new(name,vertex,Array.AsReadOnly(new[]{section}),Array.Empty<int>()));
        }
        foreach(var side in new[]{1,-1})
        {
            var label=side>0?"Left":"Right";
            var startIndex=Anchor(side*.045f,.48f,front-.035f);
            var start=body.Carapace.Vertices[startIndex];
            var fang=Scale(f.FangLength,.45f);
            var thickness=Scale(f.FangThickness,.35f);
            var curve=Scale(f.FangCurvature,.65f);
            var points=new[]{start,start+new Vector3(side*.01f,-.045f,.055f),
                start+new Vector3(-side*.012f*curve,-.11f*fang,.085f*fang),
                start+new Vector3(-side*.024f*curve,-.145f*fang,.060f*fang)};
            var chain=Chain(points,new[]{.027f*thickness,.024f*thickness,.012f*thickness,.0025f});
            var first=a.Sections.Count;
            var bones=a.Append(label+"Fang",chain,new[]{"Chelicera","FangBase","FangTip"},root);
            anchors.Add(new(label+"Fang",startIndex,Array.AsReadOnly(Enumerable.Range(first,a.Sections.Count-first).ToArray()),Array.AsReadOnly(bones)));
            chains.Add(new(-1,side,label+"Fang",bones));
            if(!p.Topology.Pedipalps)continue;
            var palIndex=Anchor(side*.095f,.48f,front-.07f);
            var pal=body.Carapace.Vertices[palIndex];
            var length=Scale(f.PedipalpLength,.40f);var thick=Scale(f.PedipalpThickness,.40f);
            var pp=new[]{pal,pal+new Vector3(side*.045f,-.02f,.065f)*length,
                pal+new Vector3(side*.06f,-.055f,.125f)*length,
                pal+new Vector3(side*.04f,-.09f,.145f)*length};
            first=a.Sections.Count;
            var pb=a.Append(label+"Pedipalp",Chain(pp,new[]{.021f*thick,.019f*thick,.022f*thick,.010f*thick}),
                new[]{"Base","Middle","Tip"},root);
            chains.Add(new(-2,side,label+"Pedipalp",pb));
            anchors.Add(new(label+"Pedipalp",palIndex,Array.AsReadOnly(Enumerable.Range(first,a.Sections.Count-first).ToArray()),Array.AsReadOnly(pb)));
        }
        int Nearest(Vector3 target)=>Enumerable.Range(0,body.Carapace.Vertices.Count)
            .MinBy(i=>Vector3.DistanceSquared(body.Carapace.Vertices[i],target));
        int Anchor(float x,float y,float z)=>Nearest(new(x*width/.17f,y,z));
    }

    private static ArticulatedAppendage Chain(Vector3[] points,float[] radii)
    {
        var axis=Vector3.Normalize(points[1]-points[0]);
        var u=Vector3.Normalize(Vector3.Cross(axis,Vector3.UnitX));var v=Vector3.Cross(axis,u);
        var socket=Enumerable.Range(0,12).Select(i=>points[0]+
            (u*MathF.Cos(MathF.Tau*i/12)+v*MathF.Sin(MathF.Tau*i/12))*radii[0]).ToArray();
        return ArticulatedAppendageGenerator.Create(socket,axis,points,radii);
    }

    private static MorphMesh Oval(Vector3 centre,float radius)
    {
        var rings=Enumerable.Range(0,9).Select(i=>
        {
            var t=i/8f;var r=radius*(.12f+.88f*MathF.Sin(MathF.PI*t));
            return new BodyMeshRing(centre+Vector3.UnitY*((t-.5f)*2*radius),Vector3.UnitX*r,Vector3.UnitZ*r);
        }).ToArray();
        return BodySectionLoft.Build(rings,12,capStart:true,capEnd:true).Mesh;
    }

    private static float Scale(float v,float range)=>LowerBodyMorphRange.Scale(v,range);
}
