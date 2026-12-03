using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class HumanoidMonsterModelTest
{
    [Test]
    public void HumanUsesOriginalBodyTopologyAndExactHeadSeam()
    {
        var p=HumanoidMonsterParameters.Human;
        var baseBody=new UpperBodyModel().Generate(p.Body);
        var result=new HumanoidMonsterModel().Generate(p).Geometry;
        Assert.That(result.Skeleton.Bones.Count,Is.EqualTo(25));
        foreach(var section in baseBody.Sections)
        {
            var actual=result.Section((int)section.Id);
            Assert.That(actual.Mesh.Vertices,Is.EqualTo(section.Mesh.Vertices));
            Assert.That(actual.Mesh.Indices,Is.EqualTo(section.Mesh.Indices));
        }
        Assert.That(result.Sections.Single(s=>s.Name=="Head").Mesh.Vertices.Count,Is.GreaterThan(1000));
        CheckSeams(result,UpperBodyPose.Preset(UpperBodyPosePreset.Flex).IndexedRotations(result.Skeleton));
    }

    [TestCase("orc")]
    [TestCase("troll")]
    [TestCase("lava-daemon")]
    [TestCase("ice-daemon")]
    [TestCase("gargoyle")]
    public void PresetsGenerateFinitePosableAnatomyWithStableSeeds(string preset)
    {
        var model=new HumanoidMonsterModel();var p=HumanoidMonsterPresets.FromSeed(preset,new(42));
        var a=model.Generate(p);var b=model.Generate(HumanoidMonsterPresets.FromSeed(preset,new(42)));
        Assert.That(b,Is.SameAs(a));
        Assert.That(a.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
        Assert.That(a.Geometry.Sections.SelectMany(s=>s.Normals).All(MorphMesh.Finite),Is.True);
        var pose=LowerBodyPoses.Sample(LowerBodyMotion.Walking,.37f);
        CheckSeams(a.Geometry,a.Rotations(pose,20,12));
        var c=model.Generate(HumanoidMonsterPresets.FromSeed(preset,new(43)));
        Assert.That(c.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices),
            Is.Not.EqualTo(a.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices)));
        if(preset.EndsWith("daemon",StringComparison.Ordinal))
        {
            Assert.That(a.Geometry.Sections.Any(s=>s.Name=="Horns"),Is.True);
            Assert.That(a.Geometry.Sections.Any(s=>s.Name=="Plates"),Is.True);
            Assert.That(a.Geometry.Sections.Count(s=>s.Name=="Plates"),Is.EqualTo(1));
        }
    }

    [Test]
    public void AlternativeLimbsAndTailExtendOnlyNeededBonesAndDigits()
    {
        var p=HumanoidMonsterParameters.Human;
        var a=HumanoidAnatomy.Fantasy with
        {
            Left=new HumanoidLimbTopology(3,HumanoidStance.Digitigrade,HumanoidFootForm.Hoof),
            Right=new HumanoidLimbTopology(4,HumanoidStance.Plantigrade,HumanoidFootForm.Paw)
        };
        p=p with {Anatomy=a,Attachments=HumanoidAttachments.None with {Tail=new(true,7,.6f,.5f,.6f)}};
        var g=new HumanoidMonsterModel().Generate(p);
        Assert.That(g.Geometry.Section((int)BodySectionId.LeftHand).DigitTips.Count,Is.EqualTo(3));
        Assert.That(g.Geometry.Section((int)BodySectionId.RightHand).DigitTips.Count,Is.EqualTo(4));
        Assert.That(g.Geometry.Section((int)BodySectionId.LeftFoot).DigitTips,Is.Empty);
        Assert.That(g.Geometry.Section((int)BodySectionId.RightFoot).DigitTips.Count,Is.EqualTo(4));
        Assert.That(g.Geometry.Skeleton.Bones.Count,Is.EqualTo(33));
        Assert.That(g.Geometry.Skeleton.Bones.Count(b=>b.Name.EndsWith("ToeSupport")),Is.EqualTo(1));
        CheckSeams(g.Geometry,g.Rotations(UpperBodyPose.Neutral,30,15));
    }

    [Test]
    public void DisplacedSurfaceProvidesStableMaterialAndHairAttributes()
    {
        var p=HumanoidMonsterPresets.Create("lava-daemon",new(42));
        var model=new HumanoidMonsterModel();var g=model.Generate(p);
        var part=g.Geometry.Section((int)BodySectionId.Torso);
        var field=g.Surface.Fields[part.Index];
        Assert.That(field.CellularCrackMask.Count,Is.EqualTo(part.Mesh.Vertices.Count));
        Assert.That(field.CellularCrackMask.Any(v=>v>0),Is.True);
        Assert.That(field.RestCoordinates,Is.Not.EqualTo(part.Mesh.Vertices));
        var surface=new BodyHairSurface(g.Geometry,false);
        var settings=BodyHairSettings.Preset(true,42);var roots=surface.Roots(settings,HairDetail.Combat);
        Assert.That(roots,Is.Not.Empty);
        var rotations=g.Rotations(LowerBodyPoses.Sample(LowerBodyMotion.Walking,.25f));
        var positions=surface.Pose(g.Geometry,rotations).Positions;
        foreach(var group in surface.Cards(g.Geometry,rotations,roots,settings,HairDetail.Combat))
        foreach(var guide in group.Guides)
            Assert.That(guide.Points[0],Is.EqualTo(guide.Root.Position(surface.Reference,positions)));
        Assert.That(model.Generate(p),Is.SameAs(g));
    }

    private static void CheckSeams(CreatureGeometry g,IReadOnlyDictionary<int,Quaternion> rotations)
    {
        var skin=g.Skeleton.SkinMatrices(rotations);
        foreach(var seam in g.Seams)
        {
            var a=g.Section(seam.First);var b=g.Section(seam.Second);
            for(var i=0;i<seam.FirstIndices.Count;i++)
            {
                var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                Assert.That(a.Mesh.Vertices[x],Is.EqualTo(b.Mesh.Vertices[y]));
                Assert.That(a.Normals[x],Is.EqualTo(b.Normals[y]));
                Assert.That(a.Weights[x].Position(a.Mesh.Vertices[x],skin),
                    Is.EqualTo(b.Weights[y].Position(b.Mesh.Vertices[y],skin)));
            }
        }
    }
}
