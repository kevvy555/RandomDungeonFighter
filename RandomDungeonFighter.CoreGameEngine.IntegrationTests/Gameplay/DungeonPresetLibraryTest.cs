using RandomDungeonFighter.CoreGameEngine.Gameplay;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class DungeonPresetLibraryTest
{
    [Test]
    public void CreateUpdateDeleteReturnCandidateWithoutChangingOriginalLibrary()
    {
        var generation=new GenerationController();generation.SetDungeonSeed(33);
        var empty=new DungeonPresetsDocument();
        var added=DungeonPresetLibrary.Edit(empty,generation.CapturePreset(" Test "),false);
        Assert.That(empty.Presets,Is.Empty);
        Assert.That(added.Presets.Single().Name,Is.EqualTo("Test"));
        generation.SetDungeonSeed(44);
        var updated=DungeonPresetLibrary.Edit(added,generation.CapturePreset("Test"),true);
        Assert.That(added.Presets.Single().DungeonSeed,Is.EqualTo(33));
        Assert.That(updated.Presets.Single().DungeonSeed,Is.EqualTo(44));
        var deleted=DungeonPresetLibrary.Delete(updated,"test");
        Assert.That(deleted.Presets,Is.Empty);
        Assert.That(updated.Presets.Count,Is.EqualTo(1));
    }

    [Test]
    public void DuplicateAndMissingNamesCannotSilentlyOverwrite()
    {
        var g=new GenerationController();
        var doc=DungeonPresetLibrary.Edit(new(),g.CapturePreset("One"),false);
        Assert.Throws<InvalidOperationException>(()=>DungeonPresetLibrary.Edit(doc,g.CapturePreset("one"),false));
        Assert.Throws<InvalidOperationException>(()=>DungeonPresetLibrary.Edit(doc,g.CapturePreset("Other"),true));
        Assert.Throws<InvalidOperationException>(()=>DungeonPresetLibrary.Delete(doc,"Other"));
        Assert.Throws<ArgumentException>(()=>DungeonPresetLibrary.Edit(doc,g.CapturePreset(" "),false));
        Assert.That(doc.Presets.Count,Is.EqualTo(1));
    }

    [Test]
    public void CaptureApplyRetainsNamesSeedAndAuthoredConfiguration()
    {
        var g=new GenerationController();
        g.GalaxyName="Test galaxy";g.CelestialBodyName="Test body";g.SetDungeonSeed(417);
        g.SetMinPlanetSize(2);g.SetMaxPlanetSize(3);g.SetLockedDoorPercent(31);
        var restored=new GenerationController();restored.ApplyPreset(g.CapturePreset("Test"));
        Assert.That(restored.GalaxyName,Is.EqualTo(g.GalaxyName));
        Assert.That(restored.CelestialBodyName,Is.EqualTo(g.CelestialBodyName));
        Assert.That(restored.DungeonSeed,Is.EqualTo(417));
        Assert.That(restored.MinPlanetSize,Is.EqualTo(2));Assert.That(restored.MaxPlanetSize,Is.EqualTo(3));
        Assert.That(restored.LockedDoorPercent,Is.EqualTo(31));
    }
}
