using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class SurfaceMaterialStyleTest
{
    [Test]
    public void EveryMaterialPresetSupportsIndependentRelief()
    {
        foreach(var kind in Enum.GetValues<CreatureSurfaceMaterial>())
        {
            var style=SurfaceMaterialStyle.Preset(kind);
            Assert.DoesNotThrow(()=>(style with {ReliefStrength=0}).Validate());
            Assert.DoesNotThrow(()=>(style with {ReliefStrength=1}).Validate());
            Assert.Throws<ArgumentOutOfRangeException>(()=>(style with {ReliefStrength=-.1f}).Validate());
        }
    }

    [Test]
    public void RegionalOverrideRetainsDefaultForOtherSections()
    {
        var skin=SurfaceMaterialStyle.Preset(CreatureSurfaceMaterial.Reptilian);
        var plate=SurfaceMaterialStyle.Preset(CreatureSurfaceMaterial.Chitin);
        var settings=new CreatureMaterialSettings(skin,[new("Hood_*",plate)],42);
        Assert.That(settings.For("Hood_L"),Is.EqualTo(plate));
        Assert.That(settings.For("Head"),Is.EqualTo(skin));
    }
}
