using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration.Noise;

public sealed class CreatureSurfaceBakerTest
{
    private static CreatureGeometry Human()=>CreatureGeometry.FromHumanoid(new UpperBodyModel().Generate(
        UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral}));
    private static SurfaceNoiseSettings Settings(int seed=42,bool protect=true)=>new(true,
        [new("*",new(seed,SurfaceNoiseAlgorithm.Perlin,12,3),.008f),
         new("*",new(seed+1,SurfaceNoiseAlgorithm.Cellular,8,1),.005f)],protect);

    [Test]
    public void DisabledSurfaceReturnsOriginalAndActiveBakeIsDeterministic()
    {
        var source=Human();
        Assert.That(CreatureSurfaceBaker.Bake(source,SurfaceNoiseSettings.Disabled).Geometry,Is.SameAs(source));
        var a=CreatureSurfaceBaker.Bake(source,Settings());var b=CreatureSurfaceBaker.Bake(source,Settings());
        var c=CreatureSurfaceBaker.Bake(source,Settings(43));
        Assert.That(a.Geometry.Skeleton,Is.SameAs(source.Skeleton));
        Assert.That(a.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices),Is.EqualTo(b.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices)));
        Assert.That(a.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices),Is.Not.EqualTo(c.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices)));
        Assert.That(a.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices),Is.Not.EqualTo(source.Sections.SelectMany(s=>s.Mesh.Vertices)));
        foreach(var part in a.Geometry.Sections)
        {
            var old=source.Section(part.Index);
            Assert.That(part.Mesh.Indices,Is.EqualTo(old.Mesh.Indices));
            Assert.That(part.Mesh.Uvs,Is.EqualTo(old.Mesh.Uvs));
            Assert.That(part.Weights,Is.SameAs(old.Weights));
            Assert.That(part.Normals.All(MorphMesh.Finite),Is.True);
            Assert.That(a.Fields[part.Index].RestCoordinates,Is.EqualTo(old.Mesh.Vertices));
            Assert.That(a.Fields[part.Index].CellularCrackMask,Is.EqualTo(b.Fields[part.Index].CellularCrackMask));
        }
    }

    [Test]
    public void NamedLayersDoNotDisplaceUnselectedParts()
    {
        var source=Human();var settings=new SurfaceNoiseSettings(true,
            [new("Torso",new(42),.015f),new("Torso",new(11,SurfaceNoiseAlgorithm.Perlin),.006f)],false);
        var result=CreatureSurfaceBaker.Bake(source,settings).Geometry;
        foreach(var part in source.Sections.Where(s=>s.Name!="Torso"))
            Assert.That(result.Section(part.Index).Mesh.Vertices,Is.EqualTo(part.Mesh.Vertices));
        Assert.That(result.Section((int)BodySectionId.Torso).Mesh.Vertices,
            Is.Not.EqualTo(source.Section((int)BodySectionId.Torso).Mesh.Vertices));
    }

    [Test]
    public void BothBodyPlansKeepRestAndPosedSeamsExact()
    {
        var human=new UpperBodyModel().Generate(UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral});
        var spider=ArachnidModel.Generate(ArachnidParameters.Neutral);
        Check(CreatureGeometry.FromHumanoid(human),LowerBodyPoses.Sample(LowerBodyMotion.Walking,.3f)
            .Rotations(human.Skeleton).ToDictionary(p=>(int)p.Key,p=>p.Value));
        Check(spider.Geometry,ArachnidPoses.Rotations(spider,ArachnidMotion.Walking,.3f));
        static void Check(CreatureGeometry source,IReadOnlyDictionary<int,Quaternion> rotations)
        {
            var result=CreatureSurfaceBaker.Bake(source,Settings()).Geometry;
            var skin=result.Skeleton.SkinMatrices(rotations);
            foreach(var seam in result.Seams)
            {
                var a=result.Section(seam.First);var b=result.Section(seam.Second);
                for(var i=0;i<seam.FirstIndices.Count;i++)
                {
                    var x=seam.FirstIndices[i];var y=seam.SecondIndices[i];
                    Assert.That(a.Mesh.Vertices[x],Is.EqualTo(b.Mesh.Vertices[y]));
                    Assert.That(a.Normals[x],Is.EqualTo(b.Normals[y]));
                    Assert.That(a.Weights[x].Position(a.Mesh.Vertices[x],skin),Is.EqualTo(b.Weights[y].Position(b.Mesh.Vertices[y],skin)));
                }
            }
        }
    }


    [Test]
    public void ProtectionKeepsDigitTipsAtOriginalPositions()
    {
        var source=Human();
        var baked=CreatureSurfaceBaker.Bake(source,Settings(protect:true)).Geometry;
        foreach(var part in source.Sections)
        foreach(var tip in part.DigitTips)
            Assert.That(baked.Section(part.Index).Mesh.Vertices[tip],Is.EqualTo(part.Mesh.Vertices[tip]));
    }

    [Test]
    public void CellularMaterialReusesBakedFieldAndMaterialOnlyLeavesGeometryUnchanged()
    {
        var source=Human();var noise=Settings();
        var material=new CreatureMaterialSettings(SurfaceMaterialStyle.Preset(CreatureSurfaceMaterial.MoltenRock),[],19);
        var baked=CreatureSurfaceBaker.Bake(source,noise);
        var prepared=CreatureSurfaceMaterials.Prepare(baked,new(noise,material));
        foreach(var part in source.Sections)
            Assert.That(prepared.Fields[part.Index].CellularCrackMask,Is.SameAs(baked.Fields[part.Index].CellularCrackMask));
        var flat=CreatureSurfaceBaker.Bake(source,SurfaceNoiseSettings.Disabled);
        var materialOnly=CreatureSurfaceMaterials.Prepare(flat,new(SurfaceNoiseSettings.Disabled,material));
        Assert.That(materialOnly.Geometry,Is.SameAs(source));
        Assert.That(materialOnly.Fields.Values.SelectMany(f=>f.CellularCrackMask).Any(v=>v>0),Is.True);
    }


    [Test]
    public void ArachnidFaceFollowsDisplacedCarapaceWithChainPivots()
    {
        var spider=ArachnidModel.Generate(ArachnidParameters.Neutral);
        var settings=new SurfaceNoiseSettings(true,[new("Carapace",new(42),.012f)],false);
        var baked=CreatureSurfaceBaker.Bake(spider.Geometry,settings);
        var aligned=ArachnidSurfaceAnchors.Follow(spider,baked);
        var carapace=spider.Geometry.Sections.Single(s=>s.Name=="Carapace");
        var moved=aligned.Geometry.Section(carapace.Index);
        Assert.That(spider.FaceAnchors,Is.Not.Empty);
        foreach(var anchor in spider.FaceAnchors)
        {
            var delta=moved.Mesh.Vertices[anchor.CarapaceVertex]-carapace.Mesh.Vertices[anchor.CarapaceVertex];
            foreach(var section in anchor.Sections)
                Assert.That(aligned.Geometry.Section(section).Mesh.Vertices,
                    Is.EqualTo(baked.Geometry.Section(section).Mesh.Vertices.Select(v=>v+delta)));
            foreach(var bone in anchor.Bones)
                Assert.That(aligned.Geometry.Skeleton.Bones[bone].Pivot,
                    Is.EqualTo(baked.Geometry.Skeleton.Bones[bone].Pivot+delta));
        }
        Assert.That(ArachnidSurfaceAnchors.Follow(spider,CreatureSurfaceBaker.Bake(spider.Geometry,SurfaceNoiseSettings.Disabled)).Geometry,
            Is.SameAs(spider.Geometry));
    }

    [Test]
    public void InvalidNoiseParametersAndExcessLayerCountAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(()=>new SurfaceNoiseSettings(true,[new("*",new(1),float.NaN)]));
        Assert.Throws<ArgumentException>(()=>new SurfaceNoiseSettings(true,Enumerable.Repeat(new SurfaceNoiseLayer("*",new(42)),17)));
    }
}
