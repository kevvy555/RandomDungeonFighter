using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class ArachnidModelTest
{
    [TestCase(2,0,false)]
    [TestCase(4,8,true)]
    [TestCase(8,6,true)]
    public void DynamicCountsAndSharedSeamsSurviveAllPoses(int pairs,int eyes,bool palps)
    {
        var p=ArachnidParameters.Neutral with {Topology=CreatureTopology.Arachnid with {LegPairs=pairs,EyeCount=eyes,Pedipalps=palps}};
        var spider=ArachnidModel.Generate(p);
        var g=spider.Geometry;
        Assert.That(spider.Chains.Count(c=>c.Pair>=0),Is.EqualTo(pairs*2));
        Assert.That(spider.Chains.Where(c=>c.Pair>=0).All(c=>c.Bones.Count==7),Is.True);
        Assert.That(g.Skeleton.Bones.Count,Is.EqualTo(2+pairs*14+6+(palps?6:0)));
        Assert.That(g.Sections.Count(s=>s.Name.StartsWith("Eye_")),Is.EqualTo(eyes));
        Assert.That(spider.Chains.Count(c=>c.Pair==-2),Is.EqualTo(palps?2:0));
        foreach(var motion in Enum.GetValues<ArachnidMotion>())
        {
            var rotations=ArachnidPoses.Rotations(spider,motion,.37f);
            var skin=g.Skeleton.SkinMatrices(rotations);
            foreach(var seam in g.Seams)
            {
                var a=g.Section(seam.First);var b=g.Section(seam.Second);
                for(var i=0;i<seam.FirstIndices.Count;i++)
                {
                    var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                    Assert.That(a.Mesh.Vertices[x],Is.EqualTo(b.Mesh.Vertices[y]));
                    Assert.That(a.Normals[x],Is.EqualTo(b.Normals[y]));
                    Assert.That(a.Weights[x].Influences,Is.EqualTo(b.Weights[y].Influences));
                    Assert.That(a.Weights[x].Position(a.Mesh.Vertices[x],skin),Is.EqualTo(b.Weights[y].Position(b.Mesh.Vertices[y],skin)));
                }
            }
            foreach(var part in g.Sections)
            {
                Assert.That(part.Mesh.Vertices.All(MorphMesh.Finite),Is.True);
                Assert.That(part.Normals.All(MorphMesh.Finite),Is.True);
                Assert.That(part.Weights.All(w=>w.Influences.Count<=4&&MathF.Abs(w.Influences.Sum(i=>i.Weight)-1)<1e-6f),Is.True);
            }
        }
    }

    [Test]
    public void SeedAndMorphsPreserveTopologyAndIndependentSides()
    {
        var p=ArachnidParameters.Neutral;
        var reference=ArachnidModel.Generate(p);
        var a=ArachnidModel.Generate(p with {Left=p.Left with {Length=.8f,Thickness=.2f}});
        foreach(var s in reference.Geometry.Sections.Where(s=>s.Name.StartsWith("RightLeg")))
            Assert.That(a.Geometry.Section(s.Index).Mesh.Vertices,Is.EqualTo(s.Mesh.Vertices));
        Assert.That(a.Geometry.Sections.Where(s=>s.Name.StartsWith("LeftLeg")).SelectMany(s=>s.Mesh.Vertices),
            Is.Not.EqualTo(reference.Geometry.Sections.Where(s=>s.Name.StartsWith("LeftLeg")).SelectMany(s=>s.Mesh.Vertices)));
        var surface=new BodyHairSurface(reference);
        foreach(var seed in Enumerable.Range(42,10))
        {
            var parameters=ArachnidPresets.FromSeed(seed,p.Topology);
            Assert.That(parameters,Is.EqualTo(ArachnidPresets.FromSeed(seed,p.Topology)));
            var g=ArachnidModel.Generate(parameters);
            Assert.That(surface.Pose(g,ArachnidPoses.Rotations(g,ArachnidMotion.Walking,.5f)).Positions.All(MorphMesh.Finite),Is.True);
        }
        foreach(var preset in CreaturePresets.Available.Where(x=>x.Topology.Plan==CreatureTopology.Arachnid.Plan))
            Assert.That(ArachnidModel.Generate(ArachnidPresets.Create(preset.Id)).Topology,Is.EqualTo(preset.Topology));
    }

    [Test]
    public void HairUsesSingleBudgetAndFollowsSelectedLeg()
    {
        var p=ArachnidParameters.Neutral;
        var a=ArachnidModel.Generate(p);
        var surface=new BodyHairSurface(a);
        var settings=new BodyHairSettings(Enum.GetValues<BodyHairRegion>().Select(r=>BodyHairStyle.Neutral with
            {Growth=r==BodyHairRegion.SpiderLeftLeg1?new HairGrowth(1,.5f):default}),42);
        var roots=surface.Roots(settings,HairDetail.Inspection);
        Assert.That(roots.Length,Is.InRange(1,HairSettings.Budget(HairDetail.Inspection).Cards));
        Assert.That(roots,Is.EqualTo(surface.Roots(settings,HairDetail.Inspection)));
        Assert.That(roots.All(r=>surface.Region(r.Triangle,r.Position(surface.Reference,surface.Reference.Vertices))==BodyHairRegion.SpiderLeftLeg1),Is.True);
        var b=ArachnidModel.Generate(p with {Left=p.Left with {Length=.8f}});
        var pose=ArachnidPoses.Rotations(b,ArachnidMotion.Walking,.25f);
        var positions=surface.Pose(b,pose).Positions;
        foreach(var group in surface.Cards(b,pose,roots,settings,HairDetail.Inspection))
        foreach(var guide in group.Guides)
            Assert.That(guide.Points[0],Is.EqualTo(guide.Root.Position(surface.Reference,positions)));
        Assert.That(surface.Roots(BodyHairSettings.Preset(false),HairDetail.Inspection),Is.Empty);
        Assert.Throws<ArgumentException>(()=>surface.Pose(ArachnidModel.Generate(p with {Topology=p.Topology with {LegPairs=3}}),pose));
    }

    [Test]
    public void InvalidMorphsAndPoseAreRejected()
    {
        var p=ArachnidParameters.Neutral;
        Assert.Throws<ArgumentOutOfRangeException>(()=>ArachnidModel.Generate(p with {Left=p.Left with {Length=float.NaN}}));
        var a=ArachnidModel.Generate(p);
        Assert.Throws<ArgumentOutOfRangeException>(()=>ArachnidPoses.Rotations(a,ArachnidMotion.Standing,0,new ArachnidJointPose(Lift:100)));
        var walk=ArachnidPoses.Rotations(a,ArachnidMotion.Walking,.1f);
        Assert.That(walk.Values.Any(q=>q!=Quaternion.Identity),Is.True);
    }
}
