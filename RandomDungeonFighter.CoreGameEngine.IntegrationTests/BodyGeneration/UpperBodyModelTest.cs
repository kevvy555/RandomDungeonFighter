using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class UpperBodyModelTest
{
    [Test]
    public void AssemblySharesSeamPositionsNormalsAndWeightsInRestAndPose()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral);
        Assert.That(body.Sections.Count,Is.EqualTo(8));
        Assert.That(body.Seams.Count,Is.EqualTo(7));
        Assert.That(body.Skeleton.Bones.Count,Is.EqualTo(16));
        var skin=body.Skeleton.SkinMatrices(new Dictionary<BodyBoneId,Quaternion>
        {
            {BodyBoneId.Thoracic,Quaternion.CreateFromAxisAngle(Vector3.UnitY,.4f)},
            {BodyBoneId.LeftUpperArm,Quaternion.CreateFromAxisAngle(Vector3.UnitZ,.6f)},
            {BodyBoneId.LeftForearm,Quaternion.CreateFromAxisAngle(Vector3.UnitX,1.2f)},
            {BodyBoneId.RightHand,Quaternion.CreateFromAxisAngle(Vector3.UnitZ,.4f)}
        });
        foreach(var seam in body.Seams)
        {
            var a=body.Section(seam.First);var b=body.Section(seam.Second);
            for(var i=0;i<seam.FirstIndices.Count;i++)
            {
                var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                Assert.That(a.Mesh.Vertices[x],Is.EqualTo(b.Mesh.Vertices[y]));
                Assert.That(a.Normals[x],Is.EqualTo(b.Normals[y]));
                Assert.That(a.Weights[x].Influences,Is.EqualTo(b.Weights[y].Influences));
                Assert.That(a.Weights[x].Position(a.Mesh.Vertices[x],skin),
                    Is.EqualTo(b.Weights[y].Position(b.Mesh.Vertices[y],skin)));
            }
        }
        foreach(var section in body.Sections)
        foreach(var weight in section.Weights)
        {
            Assert.That(weight.Influences.Count,Is.InRange(1,4));
            Assert.That(weight.Influences.Sum(x=>x.Weight),Is.EqualTo(1).Within(1e-6f));
        }
    }

    [Test]
    public void RestSkinIsIdentityAndAsymmetricMorphsMoveOnlySelectedArm()
    {
        var model=new UpperBodyModel();var p=UpperBodyParameters.Neutral;
        var a=model.Generate(p);var b=model.Generate(p with {LeftArm=p.LeftArm with {UpperLength=1}});
        var skin=a.Skeleton.SkinMatrices(new Dictionary<BodyBoneId,Quaternion>());
        foreach(var section in a.Sections)
        for(var i=0;i<section.Mesh.Vertices.Count;i++)
            Assert.That(Vector3.Distance(section.Mesh.Vertices[i],section.Weights[i].Position(section.Mesh.Vertices[i],skin)),Is.LessThan(1e-6f));
        Assert.That(b.Skeleton.Bones[(int)BodyBoneId.LeftForearm].Pivot,
            Is.Not.EqualTo(a.Skeleton.Bones[(int)BodyBoneId.LeftForearm].Pivot));
        Assert.That(b.Skeleton.Bones[(int)BodyBoneId.RightForearm].Pivot,
            Is.EqualTo(a.Skeleton.Bones[(int)BodyBoneId.RightForearm].Pivot));
        Assert.That(b.Section(BodySectionId.RightHand).Mesh.Vertices,
            Is.EqualTo(a.Section(BodySectionId.RightHand).Mesh.Vertices));
    }
}
