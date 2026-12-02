using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration.Hair;

public sealed class HairCardsTest
{
    [Test]
    public void BaldAndSeededRegionalGrowth()
    {
        var mesh=OvalHeadGenerator.Create();
        var sampler=new HairFollicles(mesh);
        var l=HeadLandmarks.Default;
        Assert.That(sampler.Generate(l,HairSettings.Preset(HairPreset.Hairless),HairDetail.Inspection),Is.Empty);
        var s=HairSettings.Preset(HairPreset.Beard);
        var roots=sampler.Generate(l,s,HairDetail.Inspection);
        Assert.That(roots,Is.Not.Empty);
        Assert.That(roots,Is.EqualTo(sampler.Generate(l,s,HairDetail.Inspection)));
        Assert.That(roots,Is.Not.EqualTo(sampler.Generate(l,HairSettings.Preset(HairPreset.Beard,43),HairDetail.Inspection)));
        Assert.That(roots.All(r=>r.Region is HairRegion.Chin or HairRegion.Jaw or HairRegion.Cheeks or HairRegion.Moustache),Is.True);
        Assert.That(roots.All(r=>Math.Abs(r.Barycentric.X+r.Barycentric.Y+r.Barycentric.Z-1)<.00001f),Is.True);
    }

    [TestCase(HairDetail.Inspection,8000)]
    [TestCase(HairDetail.Combat,2400)]
    [TestCase(HairDetail.Medium,480)]
    [TestCase(HairDetail.Distant,60)]
    public void CardBudgetAndMorphAttachments(HairDetail detail,int cap)
    {
        var model=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var settings=HairSettings.Preset(HairPreset.FullFur);
        var roots=new HairFollicles(model.Source).Generate(model.Landmarks,settings,detail);
        var positions=model.Blend(HeadParameters.Neutral with {ChinSize=1,EarSize=1});
        var cards=new HairCards(model.Basis,positions,roots,settings,detail);
        var mesh=cards.Build();
        Assert.That(mesh.TriangleCount,Is.InRange(1,cap));
        Assert.That(mesh.Indices.All(i=>i>=0&&i<mesh.Vertices.Length),Is.True);
        Assert.That(mesh.Vertices.All(MorphMesh.Finite),Is.True);
        Assert.That(mesh.Uvs.Length,Is.EqualTo(mesh.Vertices.Length));
        foreach(var g in cards.Guides)Assert.That(g.Points[0],Is.EqualTo(g.Root.Position(model.Basis,positions)));
        var before=cards.Guides.Select(g=>g.Points[0]).ToArray();
        for(var i=0;i<20;i++)cards.Step(.016f,new Vector3(.7f,-2,.1f));
        Assert.That(cards.Guides.Select(g=>g.Points[0]),Is.EqualTo(before));
        Assert.That(cards.Build().Vertices.All(MorphMesh.Finite),Is.True);
    }

    [Test]
    public void LowerDensityReducesCoverageAndMasksDoNotDuplicateRoots()
    {
        var mesh=OvalHeadGenerator.Create();var sampler=new HairFollicles(mesh);
        var a=HairSettings.Preset(HairPreset.FullFur);
        var sparse=new HairSettings(a.Regions.Select(g=>g with{Density=g.Density*.1f}),a.Seed,a.Thickness,a.Curl,a.Stiffness,a.Direction,a.Clumping,a.Variation,a.Colour);
        var dense=sampler.Generate(HeadLandmarks.Default,a,HairDetail.Inspection);
        var thin=sampler.Generate(HeadLandmarks.Default,sparse,HairDetail.Inspection);
        Assert.That(thin.Length,Is.LessThan(dense.Length));
        Assert.That(dense.Distinct().Count(),Is.EqualTo(dense.Length));
    }
}
