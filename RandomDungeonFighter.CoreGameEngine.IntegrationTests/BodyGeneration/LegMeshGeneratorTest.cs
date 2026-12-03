using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class LegMeshGeneratorTest
{
    [TestCase(1)]
    [TestCase(-1)]
    public void SegmentsShareKneeAndRespectMorphedHip(int side)
    {
        var pelvis=PelvisMeshGenerator.Create(TorsoMeshGenerator.Create(true),PelvisMorphParameters.Neutral);
        var p=LegMorphParameters.Neutral;
        var a=LegMeshGenerator.Create(pelvis,side,p);
        var b=LegMeshGenerator.Create(pelvis,side,p with {UpperLength=1,LowerLength=0,Curvature=1});
        Assert.That(BodyBoundaryLoft.Boundary(a.Upper.Mesh,a.Upper.Start),
            Is.EqualTo(BodyBoundaryLoft.Boundary(pelvis.Mesh,side>0?pelvis.LeftHip:pelvis.RightHip)));
        foreach(var leg in new[]{a,b})
        {
            Assert.That(BodyBoundaryLoft.Boundary(leg.Upper.Mesh,leg.Upper.End),
                Is.EqualTo(BodyBoundaryLoft.Boundary(leg.Lower.Mesh,leg.Lower.Start)));
            Assert.That(leg.Upper.Mesh.Normals(leg.Upper.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
            Assert.That(leg.Lower.Mesh.Normals(leg.Lower.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
        }
        Assert.That(b.Knee.Y,Is.LessThan(a.Knee.Y));
        Assert.That(b.Knee.Y-b.Ankle.Y,Is.LessThan(a.Knee.Y-a.Ankle.Y));
        Assert.That(b.Upper.Mesh.Indices,Is.EqualTo(a.Upper.Mesh.Indices));
        Assert.That(b.Lower.Mesh.Indices,Is.EqualTo(a.Lower.Mesh.Indices));
        Assert.Throws<ArgumentOutOfRangeException>(()=>LegMeshGenerator.Create(pelvis,side,p with {Fat=float.NaN}));
    }

    [Test]
    public void EveryLegMorphChangesGeometryWithoutChangingTopology()
    {
        var pelvis=PelvisMeshGenerator.Create(TorsoMeshGenerator.Create(true),PelvisMorphParameters.Neutral);
        var p=LegMorphParameters.Neutral;
        Func<float,LegMorphParameters>[] sliders=[
            v=>p with {UpperLength=v},v=>p with {LowerLength=v},v=>p with {ThighThickness=v},
            v=>p with {ThighMuscularity=v},v=>p with {KneeSize=v},v=>p with {CalfThickness=v},
            v=>p with {CalfMuscularity=v},v=>p with {ShinDefinition=v},v=>p with {AnkleThickness=v},
            v=>p with {Fat=v},v=>p with {Curvature=v}];
        foreach(var slider in sliders)
        {
            var a=LegMeshGenerator.Create(pelvis,1,slider(0));var b=LegMeshGenerator.Create(pelvis,1,slider(1));
            Assert.That(a.Upper.Mesh.Indices,Is.EqualTo(b.Upper.Mesh.Indices));
            Assert.That(a.Lower.Mesh.Indices,Is.EqualTo(b.Lower.Mesh.Indices));
            var delta=a.Upper.Mesh.Vertices.Concat(a.Lower.Mesh.Vertices)
                .Zip(b.Upper.Mesh.Vertices.Concat(b.Lower.Mesh.Vertices)).Max(v=>Vector3.Distance(v.First,v.Second));
            Assert.That(delta,Is.GreaterThan(.0001f));
        }
    }
}
