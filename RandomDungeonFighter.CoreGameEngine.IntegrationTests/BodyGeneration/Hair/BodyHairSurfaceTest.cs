using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration.Hair;

public sealed class BodyHairSurfaceTest
{
    [Test]
    public void HairlessAndFullFurUseOneDeterministicBodyBudget()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral);
        var surface=new BodyHairSurface(body);
        Assert.That(surface.Roots(BodyHairSettings.Preset(false),HairDetail.Inspection),Is.Empty);
        var settings=BodyHairSettings.Preset(true);
        foreach(var detail in Enum.GetValues<HairDetail>())
        {
            var roots=surface.Roots(settings,detail);
            Assert.That(roots.Length,Is.InRange(1,HairSettings.Budget(detail).Cards));
            Assert.That(roots,Is.EqualTo(surface.Roots(settings,detail)));
            var mesh=BodyHairSurface.Combine(surface.Cards(body,UpperBodyPose.Neutral,roots,settings,detail));
            Assert.That(mesh.TriangleCount,Is.EqualTo(roots.Length*HairSettings.Budget(detail).Segments*2));
            Assert.That(mesh.Vertices.All(MorphMesh.Finite),Is.True);
        }
    }

    [Test]
    public void RegionSelectionAndPosedRootsUseCurrentSkinnedTriangles()
    {
        var model=new UpperBodyModel();var body=model.Generate(UpperBodyParameters.Neutral);
        var surface=new BodyHairSurface(body);
        var styles=Enum.GetValues<BodyHairRegion>().Select(r=>BodyHairStyle.Neutral with
            {Growth=r==BodyHairRegion.LeftForearm?new HairGrowth(1,.4f):default}).ToArray();
        var settings=new BodyHairSettings(styles,42);
        var roots=surface.Roots(settings,HairDetail.Inspection);
        Assert.That(roots,Is.Not.Empty);
        Assert.That(roots.All(r=>surface.Region(r.Triangle,r.Position(surface.Reference,surface.Reference.Vertices))
            ==BodyHairRegion.LeftForearm),Is.True);
        var p=UpperBodyParameters.Neutral;
        var morphed=model.Generate(p with {LeftArm=p.LeftArm with {ForearmLength=.8f}});
        var pose=UpperBodyPose.Neutral with {Left=new(ElbowBend:100,ForearmTwist:35)};
        var (positions,_)=surface.Pose(morphed,pose);
        var groups=surface.Cards(morphed,pose,roots,settings,HairDetail.Inspection);
        foreach(var group in groups)
        {
            foreach(var g in group.Guides)
                Assert.That(g.Points[0],Is.EqualTo(g.Root.Position(surface.Reference,positions)));
            var before=group.Guides.Select(g=>g.Points[0]).ToArray();
            group.Step(.016f,new Vector3(.08f,-.2f,.03f));
            Assert.That(group.Guides.Select(g=>g.Points[0]),Is.EqualTo(before));
        }
    }
}
