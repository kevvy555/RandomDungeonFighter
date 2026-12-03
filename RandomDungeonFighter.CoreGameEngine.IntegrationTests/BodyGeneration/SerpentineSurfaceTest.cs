using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class SerpentineSurfaceTest
{
    [Test]
    public void RestCacheIgnoresPigmentButTracksNoiseAndMorph()
    {
        var p=new SerpentineParameters();
        Assert.That(SerpentineGenerationKey.For(p with {Skin=p.Skin with {Primary=Vector3.One}}),Is.EqualTo(SerpentineGenerationKey.For(p)));
        Assert.That(SerpentineGenerationKey.For(p with {MaterialOverrides=new CreatureMaterialSettings(SurfaceMaterialStyle.Preset(CreatureSurfaceMaterial.Chitin),[],42)}),Is.EqualTo(SerpentineGenerationKey.For(p)));
        Assert.That(SerpentineGenerationKey.For(p with {Length=5}),Is.Not.EqualTo(SerpentineGenerationKey.For(p)));
        var changed=p with {Noise=new SurfaceNoiseSettings(true,[new("SerpentineBody",new SurfaceNoiseFieldSettings(42),.003f)])};
        Assert.That(SerpentineGenerationKey.For(changed),Is.Not.EqualTo(SerpentineGenerationKey.For(p)));
        var a=SerpentineSurface.Bake(SerpentineModel.Generate(changed));
        var b=SerpentineSurface.Bake(SerpentineModel.Generate(changed));
        Assert.That(a.Geometry.Section(0).Mesh.Vertices,Is.EqualTo(b.Geometry.Section(0).Mesh.Vertices));
        Assert.That(a.Geometry.Section(0).Mesh.Vertices,Is.Not.EqualTo(SerpentineModel.Generate(changed).Geometry.Section(0).Mesh.Vertices));
        Assert.That(a.Geometry.Seams.Count,Is.EqualTo(1));
    }

    [Test]
    public void TangentsAreFiniteAndOrthogonal()
    {
        var section=SerpentineModel.Generate(new()).Geometry.Section(0);
        var tangent=MeshTangents.Calculate(section.Mesh,section.Normals);
        Assert.That(tangent.Length,Is.EqualTo(section.Mesh.Vertices.Count*4));
        Assert.That(tangent.All(float.IsFinite),Is.True);
        for(var i=0;i<section.Normals.Count;i++)
            Assert.That(MathF.Abs(Vector3.Dot(new(tangent[i*4],tangent[i*4+1],tangent[i*4+2]),section.Normals[i])),Is.LessThan(.0001f));
    }

    [Test]
    public void HoodBonesRespondToExpansion()
    {
        var g=SerpentineModel.Generate(SerpentinePresets.Create(SerpentinePreset.Cobra));
        var closed=SerpentinePoses.Rotations(g,SerpentineMotion.Idle,0,hoodExpansion:0);
        var open=SerpentinePoses.Rotations(g,SerpentineMotion.Idle,0,hoodExpansion:1);
        var hood=g.Geometry.Skeleton.Bones.First(b=>b.Name.StartsWith("Hood_",StringComparison.Ordinal));
        Assert.That(closed[hood.Index],Is.Not.EqualTo(open[hood.Index]));
    }
}
