using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class HandMeshGeneratorTest
{
    [Test]
    public void BothHandsHaveFiveDigitsAndOnlyTheWristBoundaryIsOpen()
    {
        var torso=TorsoMeshGenerator.Create();
        foreach(var side in new[]{-1,1})
        {
            var arm=ArmMeshGenerator.Create(torso,side,ArmMorphParameters.Neutral);
            var hand=HandMeshGenerator.Create(arm,HandMorphParameters.Neutral);
            Assert.That(hand.Digits.Count,Is.EqualTo(5));
            Assert.That(hand.Digits.Count(d=>d.IsThumb),Is.EqualTo(1));
            Assert.That(BodyBoundaryLoft.Boundary(hand.Mesh,hand.Wrist),Is.EqualTo(
                BodyBoundaryLoft.Boundary(arm.Forearm.Mesh,arm.Forearm.End)));
            var edges=new Dictionary<(int,int),int>();
            static (int,int) Key(int x,int y)=>(Math.Min(x,y),Math.Max(x,y));
            for(var i=0;i<hand.Mesh.Indices.Count;i+=3)
            {
                var a=hand.Mesh.Indices[i];var b=hand.Mesh.Indices[i+1];var c=hand.Mesh.Indices[i+2];
                Assert.That(Vector3.Cross(hand.Mesh.Vertices[b]-hand.Mesh.Vertices[a],
                    hand.Mesh.Vertices[c]-hand.Mesh.Vertices[a]).LengthSquared(),Is.GreaterThan(1e-20f));
                foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})
                {
                    var key=Key(x,y);edges[key]=edges.GetValueOrDefault(key)+1;
                }
            }
            Assert.That(edges.Values.All(n=>n is 1 or 2),Is.True);
            var expected=Enumerable.Range(0,hand.Wrist.Count)
                .Select(i=>Key(hand.Wrist[i],hand.Wrist[(i+1)%hand.Wrist.Count]));
            Assert.That(edges.Where(e=>e.Value==1).Select(e=>e.Key),Is.EquivalentTo(expected));
            Assert.That(hand.Mesh.Normals(hand.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
            Assert.That(hand.Mesh.Indices.Distinct().Count(),Is.EqualTo(hand.Mesh.Vertices.Count));
        }
    }

    [Test]
    public void FingerAndPalmMorphsPreserveWristAndTopology()
    {
        var arm=ArmMeshGenerator.Create(TorsoMeshGenerator.Create(),1,ArmMorphParameters.Neutral);
        var neutral=HandMorphParameters.Neutral;
        var a=HandMeshGenerator.Create(arm,neutral);
        var b=HandMeshGenerator.Create(arm,neutral with {FingerLength=1,ThumbSize=1,PalmWidth=1});
        Assert.That(a.Mesh.Indices,Is.EqualTo(b.Mesh.Indices));
        Assert.That(BodyBoundaryLoft.Boundary(a.Mesh,a.Wrist),Is.EqualTo(
            BodyBoundaryLoft.Boundary(b.Mesh,b.Wrist)));
        for(var i=0;i<5;i++)
            Assert.That(Vector3.Distance(b.Digits[i].Base,b.Digits[i].Tip),Is.GreaterThan(
                Vector3.Distance(a.Digits[i].Base,a.Digits[i].Tip)));
        Assert.That(HandMeshGenerator.Create(arm,neutral).Mesh.Vertices,Is.EqualTo(a.Mesh.Vertices));
        Assert.Throws<ArgumentOutOfRangeException>(()=>HandMeshGenerator.Create(arm,neutral with {PalmWidth=2}));
    }
}
