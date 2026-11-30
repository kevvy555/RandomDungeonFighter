using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.Godot.Tests.Storage;

public sealed class DungeonPresetPersistenceTest
{
    [Test]
    public async Task ExistingPresetStorageRoundTripsCreateUpdateAndDelete()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        try
        {
            var storage=new DesktopStorageClient(path,true);var generation=new GenerationController();
            generation.SetDungeonSeed(10);
            var doc=DungeonPresetLibrary.Edit(await storage.LoadPresetsAsync(),generation.CapturePreset("Test"),false);
            await storage.SavePresetsAsync(doc);
            var reopened=new DesktopStorageClient(path,true);
            var loaded=await reopened.LoadPresetsAsync();
            Assert.That(loaded.Presets.Single().DungeonSeed,Is.EqualTo(10));
            generation.SetDungeonSeed(11);
            await reopened.SavePresetsAsync(DungeonPresetLibrary.Edit(loaded,generation.CapturePreset("Test"),true));
            Assert.That((await storage.LoadPresetsAsync()).Presets.Single().DungeonSeed,Is.EqualTo(11));
            await storage.SavePresetsAsync(DungeonPresetLibrary.Delete(await storage.LoadPresetsAsync(),"Test"));
            Assert.That((await reopened.LoadPresetsAsync()).Presets,Is.Empty);
        }
        finally{if(Directory.Exists(path))Directory.Delete(path,true);}
    }
}
