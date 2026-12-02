using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class UpperBodyCorrectivesTest
{
    [Test]
    public void FlexAddsBoundedVolumeWithoutChangingTopologyOrBreakingSeams()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral);
        var pose=UpperBodyPose.Neutral with {Left=new(ElbowBend:135)};
        var flex=UpperBodyCorrectives.Apply(body,pose);
        Assert.That(UpperBodyCorrectives.Apply(body,UpperBodyPose.Neutral),Is.SameAs(body));
        Assert.That(flex.Section(BodySectionId.RightUpperArm).Mesh,Is.SameAs(body.Section(BodySectionId.RightUpperArm).Mesh));
        var original=body.Section(BodySectionId.LeftUpperArm);
        var corrected=flex.Section(BodySectionId.LeftUpperArm);
        var displacement=original.Mesh.Vertices.Zip(corrected.Mesh.Vertices)
            .Max(x=>Vector3.Distance(x.First,x.Second));
        Assert.That(displacement,Is.InRange(.001f,.035f));
        var skin=body.Skeleton.SkinMatrices(pose.Rotations(body.Skeleton));
        foreach(var seam in flex.Seams)
        {
            var a=flex.Section(seam.First);var b=flex.Section(seam.Second);
            for(var i=0;i<seam.FirstIndices.Count;i++)
            {
                var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                Assert.That(a.Mesh.Vertices[x],Is.EqualTo(b.Mesh.Vertices[y]));
                Assert.That(a.Normals[x],Is.EqualTo(b.Normals[y]));
                Assert.That(a.Weights[x].Position(a.Mesh.Vertices[x],skin),
                    Is.EqualTo(b.Weights[y].Position(b.Mesh.Vertices[y],skin)));
            }
        }
        foreach(var s in flex.Sections)
        {
            Assert.That(s.Mesh.Indices,Is.EqualTo(body.Section(s.Id).Mesh.Indices));
            Assert.That(s.Normals.All(MorphMesh.Finite),Is.True);
        }
    }
}
