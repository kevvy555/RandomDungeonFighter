using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class LowerBodyPartsTest
{
    private static UpperBodyParameters Neutral=>UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral};

    [Test]
    public void FullBodyUsesOneSkeletonAndExactRestAndCorrectedPosedSeams()
    {
        var body=new UpperBodyModel().Generate(Neutral);
        Assert.That(body.Skeleton.Bones.Count,Is.EqualTo(25));
        Assert.That(body.Sections.Count,Is.EqualTo(15));
        Assert.That(body.Seams.Count,Is.EqualTo(14));
        Assert.That(body.Skeleton.Bones[(int)BodyBoneId.LeftFoot].Parent,Is.EqualTo(BodyBoneId.LeftTibia));
        Assert.That(body.Skeleton.Bones[(int)BodyBoneId.LeftFibula].Parent,Is.EqualTo(BodyBoneId.LeftTibia));
        foreach(var motion in Enum.GetValues<LowerBodyMotion>())
        {
            var pose=LowerBodyPoses.Sample(motion,.37f);
            var corrected=UpperBodyCorrectives.Apply(body,pose);
            var skin=body.Skeleton.SkinMatrices(pose.Rotations(body.Skeleton));
            foreach(var seam in corrected.Seams)
            {
                var a=corrected.Section(seam.First);var b=corrected.Section(seam.Second);
                for(var i=0;i<seam.FirstIndices.Count;i++)
                {
                    var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                    Assert.That(a.Mesh.Vertices[x],Is.EqualTo(b.Mesh.Vertices[y]));
                    Assert.That(a.Normals[x],Is.EqualTo(b.Normals[y]));
                    Assert.That(a.Weights[x].Influences,Is.EqualTo(b.Weights[y].Influences));
                    Assert.That(a.Weights[x].Position(a.Mesh.Vertices[x],skin),Is.EqualTo(b.Weights[y].Position(b.Mesh.Vertices[y],skin)));
                }
            }
            foreach(var s in corrected.Sections)
            {
                Assert.That(s.Mesh.Indices,Is.EqualTo(body.Section(s.Id).Mesh.Indices));
                Assert.That(s.Normals.All(MorphMesh.Finite),Is.True);
                Assert.That(s.Weights.All(w=>w.Influences.Count is >=1 and <=4&&MathF.Abs(w.Influences.Sum(i=>i.Weight)-1)<1e-6f),Is.True);
            }
        }
    }

    [Test]
    public void IndependentMorphsAndPresetsPreserveReferenceTopology()
    {
        var model=new UpperBodyModel();var neutral=Neutral;var p=neutral.Lower!;
        var a=model.Generate(neutral);
        var b=model.Generate(neutral with {Lower=p with {LeftLeg=p.LeftLeg with {UpperLength=1,CalfThickness=0},
            LeftFoot=p.LeftFoot with {ToeLength=1,Width=1}}});
        Assert.That(a.Section(BodySectionId.RightFoot).Mesh.Vertices,Is.EqualTo(b.Section(BodySectionId.RightFoot).Mesh.Vertices));
        Assert.That(a.Skeleton.Bones[(int)BodyBoneId.LeftFoot].Pivot,Is.Not.EqualTo(b.Skeleton.Bones[(int)BodyBoneId.LeftFoot].Pivot));
        Assert.That(a.Skeleton.Bones[(int)BodyBoneId.RightFoot].Pivot,Is.EqualTo(b.Skeleton.Bones[(int)BodyBoneId.RightFoot].Pivot));
        var surface=new BodyHairSurface(a);
        var variants=Enum.GetValues<UpperBodyMorphPreset>().Select(x=>UpperBodyMorphPresets.Create(x) with
            {Lower=LowerBodyMorphPresets.Create(x)}).Concat(Enumerable.Range(42,8).Select(seed=>UpperBodyMorphPresets.FromSeed(seed) with
            {Lower=LowerBodyMorphPresets.FromSeed(seed)}));
        foreach(var variant in variants)
        {
            var geometry=model.Generate(variant);
            foreach(var section in geometry.Sections)
                Assert.That(section.Mesh.Indices,Is.EqualTo(a.Section(section.Id).Mesh.Indices),section.Id.ToString());
            Assert.That(surface.Pose(geometry,UpperBodyPose.Neutral).Positions.All(MorphMesh.Finite),Is.True);
        }
        Assert.That(LowerBodyMorphPresets.FromSeed(42),Is.EqualTo(LowerBodyMorphPresets.FromSeed(42)));
    }

    [Test]
    public void LowerBodyHairUsesIndependentRegionsAndTracksMorphedPosedSurface()
    {
        var model=new UpperBodyModel();var p=Neutral;var a=model.Generate(p);var surface=new BodyHairSurface(a);
        var selected=new[]{BodyHairRegion.LeftUpperThigh,BodyHairRegion.LeftLowerThigh,BodyHairRegion.LeftShin,
            BodyHairRegion.LeftCalf,BodyHairRegion.LeftAnkle,BodyHairRegion.LeftFoot,BodyHairRegion.LeftToes};
        var styles=Enum.GetValues<BodyHairRegion>().Select(r=>BodyHairStyle.Neutral with
            {Growth=selected.Contains(r)?new HairGrowth(1,.4f):default}).ToArray();
        var settings=new BodyHairSettings(styles,42);
        var roots=surface.Roots(settings,HairDetail.Inspection);
        Assert.That(roots,Is.Not.Empty);
        Assert.That(roots.All(r=>selected.Contains(surface.Region(r.Triangle,r.Position(surface.Reference,surface.Reference.Vertices)))),Is.True);
        var lower=p.Lower!;
        var morphed=model.Generate(p with {Lower=lower with {LeftLeg=lower.LeftLeg with {LowerLength=.8f}}});
        var pose=LowerBodyPoses.Sample(LowerBodyMotion.Walking,.25f);
        var corrected=UpperBodyCorrectives.Apply(morphed,pose);
        var (positions,_)=surface.Pose(corrected,pose);
        var groups=surface.Cards(corrected,pose,roots,settings,HairDetail.Inspection);
        foreach(var group in groups)
        foreach(var guide in group.Guides)
            Assert.That(guide.Points[0],Is.EqualTo(guide.Root.Position(surface.Reference,positions)));
    }
}
