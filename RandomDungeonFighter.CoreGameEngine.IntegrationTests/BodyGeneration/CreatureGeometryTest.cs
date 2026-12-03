using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class CreatureGeometryTest
{
    [Test]
    public void IndexedSectionsReuseExactSeamAndSkinContract()
    {
        var root=new IndexedBodySkeleton(new[]{new IndexedBodyBone(0,null,Vector3.Zero,"Root")});
        BodyMeshRing Ring(float y)=>new(new Vector3(0,y,0),Vector3.UnitX*.1f,Vector3.UnitZ*.1f);
        var a=BodySectionLoft.Build(new[]{Ring(0),Ring(.3f)},12,capStart:true);
        var b=BodySectionLoft.Build(new[]{Ring(.3f),Ring(.6f)},12,capEnd:true);
        IndexedBodySection Part(int id,string name,BodySectionMesh mesh,int bone=0)
            =>new(id,name,mesh.Mesh,mesh.Mesh.Normals(mesh.Mesh.Vertices),
                Enumerable.Repeat(BodySkinWeight.Rigid(bone),mesh.Mesh.Vertices.Count).ToArray());
        var first=Part(10,"First",a);var second=Part(20,"Second",b);
        var seam=new IndexedBodySeam(10,a.End,20,b.Start);
        var g=new CreatureGeometry(root,new[]{first,second},new[]{seam});
        for(var i=0;i<a.End.Count;i++)
        {
            Assert.That(g.Section(10).Mesh.Vertices[a.End[i]],Is.EqualTo(g.Section(20).Mesh.Vertices[b.Start[i]]));
            Assert.That(g.Section(10).Normals[a.End[i]],Is.EqualTo(g.Section(20).Normals[b.Start[i]]));
        }
        Assert.Throws<ArgumentException>(()=>new CreatureGeometry(root,new[]{first,Part(20,"Second",b,1)},new[]{seam}));
        Assert.Throws<InvalidOperationException>(()=>new CreatureGeometry(root,new[]{first,second},
            new[]{seam with {SecondIndices=b.Start.Reverse().ToArray()}}));
    }

    [Test]
    public void HumanoidCanBeAdaptedWithoutRebuildingMeshTopology()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral});
        var generic=CreatureGeometry.FromHumanoid(body);
        Assert.That(generic.Skeleton,Is.SameAs(body.Skeleton.Indexed));
        Assert.That(generic.Sections.Count,Is.EqualTo(body.Sections.Count));
        Assert.That(generic.TriangleCount,Is.EqualTo(body.TriangleCount));
        foreach(var part in body.Sections)
        {
            Assert.That(generic.Section((int)part.Id).Mesh,Is.SameAs(part.Mesh));
            Assert.That(generic.Section((int)part.Id).Weights,Is.SameAs(part.Weights));
        }
    }
}
