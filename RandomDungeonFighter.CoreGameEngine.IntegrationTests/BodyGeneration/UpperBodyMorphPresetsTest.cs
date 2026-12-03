using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class UpperBodyMorphPresetsTest
{
    [Test]
    public void SeedIsDeterministicAndPresetsHaveDistinctGeometry()
    {
        var model=new UpperBodyModel();
        var a=UpperBodyMorphPresets.FromSeed(42);var b=UpperBodyMorphPresets.FromSeed(42);
        Assert.That(a.Torso,Is.EqualTo(b.Torso));Assert.That(a.Neck,Is.EqualTo(b.Neck));
        Assert.That(a.LeftArm,Is.EqualTo(b.LeftArm));Assert.That(a.LeftHand,Is.EqualTo(b.LeftHand));
        Assert.That(a.LeftArm,Is.EqualTo(a.RightArm));Assert.That(a.LeftHand,Is.EqualTo(a.RightHand));
        Assert.That(UpperBodyMorphPresets.FromSeed(43).LeftArm,Is.Not.EqualTo(a.LeftArm));
        var neutral=model.Generate(UpperBodyMorphPresets.Create(UpperBodyMorphPreset.Neutral));
        foreach(var preset in Enum.GetValues<UpperBodyMorphPreset>().Where(p=>p!=UpperBodyMorphPreset.Neutral))
        {
            var body=model.Generate(UpperBodyMorphPresets.Create(preset));
            Assert.That(body.Section(BodySectionId.Torso).Mesh.Vertices,
                Is.Not.EqualTo(neutral.Section(BodySectionId.Torso).Mesh.Vertices),preset.ToString());
            Assert.That(body.Seams.Count,Is.EqualTo(neutral.Seams.Count));
        }
    }
}
