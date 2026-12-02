using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class FootMeshGeneratorTest
{
    [TestCase(1)]
    [TestCase(-1)]
    public void FootHasFiveConnectedRigidDigitsAndOnlyAnkleBoundary(int side)
    {
        var pelvis=PelvisMeshGenerator.Create(TorsoMeshGenerator.Create(true),PelvisMorphParameters.Neutral);
        var leg=LegMeshGenerator.Create(pelvis,side,LegMorphParameters.Neutral);
        var foot=FootMeshGenerator.Create(leg,FootMorphParameters.Neutral);
        Assert.That(foot.Digits.Count,Is.EqualTo(5));
        Assert.That(foot.Digits.Count(d=>d.IsBigToe),Is.EqualTo(1));
        Assert.That(BodyBoundaryLoft.Boundary(foot.Mesh,foot.Ankle),
            Is.EqualTo(BodyBoundaryLoft.Boundary(leg.Lower.Mesh,leg.Lower.End)));
        var edges=new Dictionary<(int,int),int>();
        static (int,int) Key(int a,int b)=>(Math.Min(a,b),Math.Max(a,b));
        for(var i=0;i<foot.Mesh.Indices.Count;i+=3)
        {
            var a=foot.Mesh.Indices[i];var b=foot.Mesh.Indices[i+1];var c=foot.Mesh.Indices[i+2];
            foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})
            {
                var k=Key(x,y);edges[k]=edges.GetValueOrDefault(k)+1;
            }
        }
        Assert.That(edges.Values.All(n=>n is 1 or 2),Is.True);
        Assert.That(edges.Where(x=>x.Value==1).Select(x=>x.Key),Is.EquivalentTo(
            Enumerable.Range(0,foot.Ankle.Count).Select(i=>Key(foot.Ankle[i],foot.Ankle[(i+1)%foot.Ankle.Count]))));
        Assert.That(foot.Mesh.Indices.Distinct().Count(),Is.EqualTo(foot.Mesh.Vertices.Count));
        var p=FootMorphParameters.Neutral;
        var large=FootMeshGenerator.Create(leg,p with {Length=1,Width=1,ToeLength=1,BigToeSize=1});
        Assert.That(large.Mesh.Indices,Is.EqualTo(foot.Mesh.Indices));
        Assert.That(large.Digits[0].Tip.Z,Is.GreaterThan(foot.Digits[0].Tip.Z));
        Assert.That(large.Mesh.Normals(large.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
        Assert.Throws<ArgumentOutOfRangeException>(()=>FootMeshGenerator.Create(leg,p with {ToeSpacing=-1}));
    }

    [Test]
    public void EveryFootMorphChangesGeometryWithoutChangingTopology()
    {
        var pelvis=PelvisMeshGenerator.Create(TorsoMeshGenerator.Create(true),PelvisMorphParameters.Neutral);
        var leg=LegMeshGenerator.Create(pelvis,1,LegMorphParameters.Neutral);
        var p=FootMorphParameters.Neutral;
        Func<float,FootMorphParameters>[] sliders=[
            v=>p with {Length=v},v=>p with {Width=v},v=>p with {Height=v},v=>p with {HeelSize=v},
            v=>p with {Arch=v},v=>p with {ToeLength=v},v=>p with {ToeThickness=v},
            v=>p with {BigToeSize=v},v=>p with {ToeSpacing=v},v=>p with {ToeTaper=v}];
        foreach(var slider in sliders)
        {
            var a=FootMeshGenerator.Create(leg,slider(0));var b=FootMeshGenerator.Create(leg,slider(1));
            Assert.That(a.Mesh.Indices,Is.EqualTo(b.Mesh.Indices));
            Assert.That(a.Mesh.Vertices.Zip(b.Mesh.Vertices).Max(v=>Vector3.Distance(v.First,v.Second)),Is.GreaterThan(.0001f));
        }
    }
}
