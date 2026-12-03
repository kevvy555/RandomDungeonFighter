using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class SerpentineModelTest
{
    [Test]
    public void ContinuousBodyAndSpineAreDeterministic()
    {
        var p=new SerpentineParameters{Identity=new(123)};
        var a=SerpentineModel.Generate(p);var b=SerpentineModel.Generate(p);
        var section=a.Geometry.Section(0);
        Assert.That(section.Mesh.Vertices,Is.EqualTo(b.Geometry.Section(0).Mesh.Vertices));
        Assert.That(section.Mesh.Indices,Is.EqualTo(b.Geometry.Section(0).Mesh.Indices));
        Assert.That(a.Geometry.Skeleton.Bones.Count,Is.EqualTo(p.SpineBones+2));
        Assert.That(a.Geometry.Skeleton.Bones.Take(p.SpineBones).Skip(1).All(x=>x.Parent==x.Index-1),Is.True);
        Assert.That(section.Weights.All(w=>MathF.Abs(w.Influences.Sum(i=>i.Weight)-1)<1e-5f),Is.True);
        Assert.That(section.Mesh.Uvs.Count,Is.EqualTo(section.Mesh.Vertices.Count));
        Assert.That(section.Normals.All(MorphMesh.Finite),Is.True);
        CreatureTopology.Serpentine.Validate();
        Assert.That(CreatureTopology.Serpentine.WalkingLegCount,Is.Zero);
    }

    [TestCase(SerpentineDetail.Low)]
    [TestCase(SerpentineDetail.Medium)]
    [TestCase(SerpentineDetail.High)]
    [TestCase(SerpentineDetail.Ultra)]
    public void ResolutionAndTailTaperAreIndependentOfSpine(SerpentineDetail detail)
    {
        var p=new SerpentineParameters{Detail=detail,SpineBones=16};
        var geometry=SerpentineModel.Generate(p);
        Assert.That(geometry.Geometry.Skeleton.Bones.Count,Is.EqualTo(18));
        var (rings,sectors)=p.Resolution;
        Assert.That(geometry.Loft.Mesh.TriangleCount,Is.EqualTo((2*rings-1)*sectors));
        Assert.That(geometry.Loft.Rings[^1].Width.Length(),Is.LessThan(geometry.Loft.Rings[0].Width.Length()));
    }

    [Test]
    public void PresetsAndPoseRespectSeamAndSkinContract()
    {
        foreach(var preset in Enum.GetValues<SerpentinePreset>())
        {
            var p=SerpentinePresets.FromSeed(preset,42);var g=SerpentineModel.Generate(p);
            Assert.That(p,Is.EqualTo(SerpentinePresets.FromSeed(preset,42)));
            var seam=g.Geometry.Seams.Single();
            foreach(var motion in Enum.GetValues<SerpentineMotion>())
            {
                var rotations=SerpentinePoses.Rotations(g,motion,1,30,5);
                var skin=g.Geometry.Skeleton.SkinMatrices(rotations);
                var a=g.Geometry.Section(seam.First);var b=g.Geometry.Section(seam.Second);
                for(var i=0;i<seam.FirstIndices.Count;i++)
                {
                    var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                    Assert.That(a.Weights[x].Position(a.Mesh.Vertices[x],skin),Is.EqualTo(b.Weights[y].Position(b.Mesh.Vertices[y],skin)));
                }
            }
        }
    }

    [Test]
    public void InvalidProfilesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(()=>SerpentineModel.Generate(new(){Length=float.NaN}));
        Assert.Throws<ArgumentOutOfRangeException>(()=>SerpentineModel.Generate(new(){SpineBones=1}));
    }
}
