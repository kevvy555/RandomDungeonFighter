using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class BodySectionLoftTest
{
    private static BodyMeshRing Ring(float y,float width=1,float depth=.6f)
        =>new(new Vector3(0,y,0),Vector3.UnitX*width,Vector3.UnitZ*depth);

    [Test]
    public void SharedRingProducesIdenticalOrderedBoundaryVertices()
    {
        var joint=Ring(1,.75f,.4f);
        var first=BodySectionLoft.Build([Ring(0),joint],32,true);
        var second=BodySectionLoft.Build([joint,Ring(2,.5f,.3f)],32,false,true);
        Assert.That(first.End.Select(i=>first.Mesh.Vertices[i]),
            Is.EqualTo(second.Start.Select(i=>second.Mesh.Vertices[i])));
        Assert.That(first.Mesh.TriangleCount,Is.EqualTo(96));
        Assert.That(second.Mesh.TriangleCount,Is.EqualTo(96));
        Assert.That(first.Mesh.Normals(first.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
    }

    [Test]
    public void CappedLoftHasClosedEdgesAndOutwardNormals()
    {
        var mesh=BodySectionLoft.Build([Ring(0),Ring(1),Ring(2)],24,true,true).Mesh;
        var edges=new Dictionary<(int,int),int>();
        for(var i=0;i<mesh.Indices.Count;i+=3)
        {
            var a=mesh.Indices[i];var b=mesh.Indices[i+1];var c=mesh.Indices[i+2];
            foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})
            {
                var key=(Math.Min(x,y),Math.Max(x,y));
                edges[key]=edges.GetValueOrDefault(key)+1;
            }
        }
        Assert.That(edges.Values.All(n=>n==2),Is.True);
        var normals=mesh.Normals(mesh.Vertices);
        for(var i=24;i<48;i++)
        {
            var p=mesh.Vertices[i];
            Assert.That(Vector3.Dot(normals[i],new Vector3(p.X,0,p.Z)),Is.GreaterThan(0));
        }
        Assert.That(normals[^2].Y,Is.LessThan(0));
        Assert.That(normals[^1].Y,Is.GreaterThan(0));
    }

    [Test]
    public void SmallTaperedFeaturesRemainValidWithoutAllowingParallelFrames()
    {
        var mesh=BodySectionLoft.Build([Ring(0,.001f,.0005f),Ring(.001f,.00004f,.00002f)],12,true,true).Mesh;
        Assert.That(mesh.TriangleCount,Is.EqualTo(48));
        Assert.That(mesh.Normals(mesh.Vertices).All(MorphMesh.Finite),Is.True);
        var invalid=new BodyMeshRing(Vector3.UnitY,Vector3.UnitX,Vector3.UnitX*.001f);
        Assert.Throws<ArgumentException>(()=>BodySectionLoft.Build([Ring(0),invalid]));
    }

    [Test]
    public void RepeatedGeometryIsDeterministicAndInvalidInputsFail()
    {
        var rings=new[]{Ring(0),Ring(1,.8f),Ring(2,.5f)};
        var a=BodySectionLoft.Build(rings);var b=BodySectionLoft.Build(rings);
        Assert.That(a.Mesh.Vertices,Is.EqualTo(b.Mesh.Vertices));
        Assert.That(a.Mesh.Indices,Is.EqualTo(b.Mesh.Indices));
        Assert.Throws<ArgumentOutOfRangeException>(()=>BodySectionLoft.Build(rings,4));
        Assert.Throws<ArgumentException>(()=>BodySectionLoft.Build([Ring(0),Ring(0)]));
        Assert.Throws<ArgumentException>(()=>BodySectionLoft.Build([Ring(0),Ring(1,0)]));
    }
}
