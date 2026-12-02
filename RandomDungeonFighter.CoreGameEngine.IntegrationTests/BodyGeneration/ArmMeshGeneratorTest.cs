using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class ArmMeshGeneratorTest
{
    [Test]
    public void ShoulderElbowAndNeckConsumeExactBoundarySamples()
    {
        var torso=new TorsoMorphModel().Generate(new Dictionary<TorsoMorph,float>{
            {TorsoMorph.ShoulderWidth,.8f},{TorsoMorph.Height,.9f}});
        foreach(var side in new[]{-1,1})
        {
            var arm=ArmMeshGenerator.Create(torso,side,ArmMorphParameters.Neutral);
            Assert.That(BodyBoundaryLoft.Boundary(arm.Upper.Mesh,arm.Upper.Start),Is.EqualTo(
                BodyBoundaryLoft.Boundary(torso.Mesh,side>0?torso.LeftShoulder:torso.RightShoulder)));
            Assert.That(BodyBoundaryLoft.Boundary(arm.Upper.Mesh,arm.Upper.End),Is.EqualTo(
                BodyBoundaryLoft.Boundary(arm.Forearm.Mesh,arm.Forearm.Start)));
            Assert.That(arm.Upper.Mesh.Normals(arm.Upper.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
        }
        var neck=NeckMeshGenerator.Create(torso,NeckMorphParameters.Neutral);
        Assert.That(BodyBoundaryLoft.Boundary(neck.Section.Mesh,neck.Section.Start),Is.EqualTo(
            BodyBoundaryLoft.Boundary(torso.Mesh,torso.Neck)));
    }

    [Test]
    public void ArmLengthsChangeDownstreamPivotsAndThicknessDoesNot()
    {
        var torso=TorsoMeshGenerator.Create();
        var neutral=ArmMorphParameters.Neutral;
        var a=ArmMeshGenerator.Create(torso,1,neutral);
        var b=ArmMeshGenerator.Create(torso,1,neutral with {UpperLength=1});
        var c=ArmMeshGenerator.Create(torso,1,neutral with {UpperThickness=1});
        Assert.That(Vector3.Distance(b.Elbow,b.Shoulder),Is.GreaterThan(Vector3.Distance(a.Elbow,a.Shoulder)));
        Assert.That(Vector3.Distance(b.Wrist,b.Elbow),Is.EqualTo(Vector3.Distance(a.Wrist,a.Elbow)).Within(1e-6f));
        Assert.That(c.Elbow,Is.EqualTo(a.Elbow));
        Assert.That(c.Wrist,Is.EqualTo(a.Wrist));
        Assert.That(c.Upper.Mesh.Vertices,Is.Not.EqualTo(a.Upper.Mesh.Vertices));
        Assert.That(c.Upper.Mesh.Indices,Is.EqualTo(a.Upper.Mesh.Indices));
        Assert.Throws<ArgumentOutOfRangeException>(()=>ArmMeshGenerator.Create(torso,1,neutral with {Bicep=float.NaN}));
    }

    [Test]
    public void LeftAndRightRestPivotsMirrorAndNeckLengthIsAdjustable()
    {
        var torso=TorsoMeshGenerator.Create();
        var a=ArmMeshGenerator.Create(torso,1,ArmMorphParameters.Neutral);
        var b=ArmMeshGenerator.Create(torso,-1,ArmMorphParameters.Neutral);
        Assert.That(Vector3.Distance(new Vector3(-a.Wrist.X,a.Wrist.Y,a.Wrist.Z),b.Wrist),Is.LessThan(1e-6f));
        var neck=NeckMeshGenerator.Create(torso,NeckMorphParameters.Neutral);
        var longNeck=NeckMeshGenerator.Create(torso,NeckMorphParameters.Neutral with {Length=1});
        Assert.That(longNeck.Top.Y,Is.GreaterThan(neck.Top.Y));
        Assert.That(neck.Section.Mesh.Indices,Is.EqualTo(longNeck.Section.Mesh.Indices));
    }
}
