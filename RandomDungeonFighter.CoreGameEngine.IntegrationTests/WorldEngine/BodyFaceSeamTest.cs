using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class BodyFaceSeamTest
{
    [Test]
    public void FillsOnlyDifferenceBetweenTwoContours()
    {
        var face=new BodyChunkFace(2,true);
        FaceSolidContour Line(double height)=>new([new(new(0,height,0),new(16,height,0))],new(0,0,0),true);
        var mesh=BodyFaceSeam.Build(face,Line(4),Line(6),1);
        double area=0;
        for(int i=0;i<mesh.Indices.Length;i+=3)
            area+=Vector3D.Cross(mesh.Vertices[mesh.Indices[i+1]]-mesh.Vertices[mesh.Indices[i]],
                mesh.Vertices[mesh.Indices[i+2]]-mesh.Vertices[mesh.Indices[i]]).Length()/2;
        Assert.That(area,Is.EqualTo(32).Within(1e-8));
        Assert.That(mesh.Vertices.All(v=>v.Z==16&&v.Y>=4&&v.Y<=6),Is.True);
        Assert.That(mesh.Normals.All(n=>n.Z==1),Is.True);
    }

    [Test]
    public void ClosedUndergroundContourCapsOnlyTheOpening()
    {
        var face=new BodyChunkFace(0,false);
        var a=new Vector3D(5,5,0);var b=new Vector3D(9,5,0);
        var c=new Vector3D(9,9,0);var d=new Vector3D(5,9,0);
        var mesh=BodyFaceSeam.Build(face,new([],new(0,0,0),true),
            new([new(a,b),new(b,c),new(c,d),new(d,a)],new(0,0,0),true),7);
        Assert.That(mesh.Vertices.Length,Is.GreaterThan(0));
        Assert.That(mesh.Vertices.All(v=>v.X==0&&v.Y>=5&&v.Y<=9&&v.Z>=5&&v.Z<=9),Is.True);
        Assert.That(mesh.Normals.All(n=>n.X==1),Is.True);
        Assert.That(mesh.Revision,Is.EqualTo(7));
    }
}
