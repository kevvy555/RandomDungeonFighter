using NUnit.Framework;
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
}
