using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.DAL.Tests.Storage;

public sealed class DesktopStorageClientTest
{
    private string _directory = null!;

    [SetUp]
    public void SetUp() => _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public async Task MissingSettingsAreCreatedWithoutReenteringSettingsGate()
    {
        var storage = new DesktopStorageClient(_directory, failOnReadError: true);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var settings = await storage.LoadSettingsAsync(cancellation.Token);
        Assert.That(settings, Is.Not.Null);
        Assert.That(File.Exists(Path.Combine(_directory, "settings.json")), Is.True);
    }

    [TestCase("savegame-session.json")]
    [TestCase("savegame-world.json")]
    public void IncompleteSplitSaveIsDistinguishedFromMissingAndCompleteSave(string firstFile)
    {
        var storage = new DesktopStorageClient(_directory, failOnReadError: true);
        Assert.That(storage.HasIncompleteSplitSave(), Is.False);
        Assert.That(storage.SplitSaveGameExists(), Is.False);
        File.WriteAllText(Path.Combine(_directory, firstFile), "{}");
        Assert.That(storage.HasIncompleteSplitSave(), Is.True);
        Assert.That(storage.SplitSaveGameExists(), Is.False);
        var secondFile = firstFile == "savegame-session.json" ? "savegame-world.json" : "savegame-session.json";
        File.WriteAllText(Path.Combine(_directory, secondFile), "{}");
        Assert.That(storage.HasIncompleteSplitSave(), Is.False);
        Assert.That(storage.SplitSaveGameExists(), Is.True);
    }

    [Test]
    public async Task StrictLoadDoesNotReplaceCorruptCharacterDocument()
    {
        var storage = new DesktopStorageClient(_directory, failOnReadError: true);
        var path = Path.Combine(_directory, "characters.json");
        await File.WriteAllTextAsync(path, "not json");
        Assert.ThrowsAsync<System.Text.Json.JsonException>(async () => await storage.LoadCharactersAsync());
        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo("not json"));
    }
    [Test]
    public async Task SerializationFailurePreservesPreviouslyCommittedGeneration()
    {
        var storage=new DesktopStorageClient(_directory,true);
        var first=new PhysicalSaveDocument{GenerationId=Guid.NewGuid()};
        await storage.SavePhysicalAsync(first);
        var bad=new PhysicalSaveDocument{GenerationId=Guid.NewGuid()};
        bad.Session.TotalGameSeconds=double.NaN;
        Assert.ThrowsAsync<ArgumentException>(async()=>await storage.SavePhysicalAsync(bad));
        Assert.That((await storage.LoadPhysicalSaveAsync())!.GenerationId,Is.EqualTo(first.GenerationId));
        Assert.That(Directory.GetFiles(_directory,"*.tmp"),Is.Empty);
    }

    [Test]
    public async Task CorruptCommittedGenerationIsPreserved()
    {
        var storage=new DesktopStorageClient(_directory,true);
        var path=Path.Combine(_directory,"savegame-physical.json");
        await File.WriteAllTextAsync(path,"corrupt");
        Assert.ThrowsAsync<System.Text.Json.JsonException>(async()=>await storage.SavePhysicalAsync(new PhysicalSaveDocument{GenerationId=Guid.NewGuid()}));
        Assert.That(await File.ReadAllTextAsync(path),Is.EqualTo("corrupt"));
    }

    [Test]
    public async Task CancelledSaveRetainsCommittedGeneration()
    {
        var storage=new DesktopStorageClient(_directory,true);
        var first=new PhysicalSaveDocument{GenerationId=Guid.NewGuid()};
        await storage.SavePhysicalAsync(first);
        using var cancellation=new CancellationTokenSource();
        cancellation.Cancel();
        Assert.CatchAsync<OperationCanceledException>(async()=>await storage.SavePhysicalAsync(
            new PhysicalSaveDocument{GenerationId=Guid.NewGuid()},cancellation.Token));
        Assert.That((await storage.LoadPhysicalSaveAsync())!.GenerationId,Is.EqualTo(first.GenerationId));
    }
    [Test]
    public async Task SettingsRoundTripIndependentlyOfCommittedWorldGeneration()
    {
        var storage=new DesktopStorageClient(_directory,true);
        var generation=new PhysicalSaveDocument{GenerationId=Guid.NewGuid()};
        await storage.SavePhysicalAsync(generation);
        var settings=new GameSettings{DisplayWidth=1600,DisplayHeight=900,VSync=false,
            MasterVolume=.35f,GameTimeSettings=new GameTimeSettings{GameTimeMultiplier=7}};
        await storage.SaveSettingsAsync(settings);
        var restored=await storage.LoadSettingsAsync();
        Assert.That(restored.DisplayWidth,Is.EqualTo(1600));
        Assert.That(restored.DisplayHeight,Is.EqualTo(900));
        Assert.That(restored.VSync,Is.False);
        Assert.That(restored.MasterVolume,Is.EqualTo(.35f));
        Assert.That(restored.GameTimeSettings.GameTimeMultiplier,Is.EqualTo(7));
        Assert.That((await storage.LoadPhysicalSaveAsync())!.GenerationId,Is.EqualTo(generation.GenerationId));
    }
}
