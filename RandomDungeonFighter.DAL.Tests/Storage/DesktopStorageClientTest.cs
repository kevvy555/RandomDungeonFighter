using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.DAL.Storage;
using RandomDungeonFighter.DAL.Tests.Support;

namespace RandomDungeonFighter.DAL.Tests.Storage;

[TestFixture]
public sealed class DesktopStorageClientTest
{
    [Test]
    public async Task LoadCharactersAsync_missing_file_returns_empty_document()
    {
        using var temp = new TempDirectoryFixture();
        var client = new DesktopStorageClient(temp.Path);

        var doc = await client.LoadCharactersAsync();

        Assert.That(doc.Characters, Is.Empty);
    }

    [Test]
    public async Task SaveCharactersAsync_round_trips()
    {
        using var temp = new TempDirectoryFixture();
        var client = new DesktopStorageClient(temp.Path);
        var id = Guid.NewGuid();
        var doc = new CharactersDocument
        {
            Characters = [new CharacterDto { CharacterId = id.ToString(), Name = "Hero" }]
        };

        await client.SaveCharactersAsync(doc);
        var loaded = await client.LoadCharactersAsync();

        Assert.That(loaded.Characters, Has.Count.EqualTo(1));
        Assert.That(loaded.Characters[0].Name, Is.EqualTo("Hero"));
    }

    [Test]
    public async Task LoadCharactersAsync_invalid_json_returns_empty_document()
    {
        using var temp = new TempDirectoryFixture();
        var client = new DesktopStorageClient(temp.Path);
        await File.WriteAllTextAsync(Path.Combine(temp.Path, "characters.json"), "not-json");

        var doc = await client.LoadCharactersAsync();

        Assert.That(doc.Characters, Is.Empty);
    }

    [Test]
    public async Task LoadItemsAsync_missing_file_returns_empty_document()
    {
        using var temp = new TempDirectoryFixture();
        var client = new DesktopStorageClient(temp.Path);

        var doc = await client.LoadItemsAsync();

        Assert.That(doc.Items, Is.Empty);
    }

    [Test]
    public async Task LoadSettingsAsync_missing_file_creates_default_settings_file()
    {
        using var temp = new TempDirectoryFixture();
        var client = new DesktopStorageClient(temp.Path);

        var settings = await client.LoadSettingsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(settings, Is.Not.Null);
            Assert.That(File.Exists(Path.Combine(temp.Path, "settings.json")), Is.True);
        });
    }

    [Test]
    public async Task SaveSettingsAsync_round_trips_core_settings()
    {
        using var temp = new TempDirectoryFixture();
        var client = new DesktopStorageClient(temp.Path);
        var original = new GameSettings { WindowWidth = 1920, WindowHeight = 1080 };

        await client.SaveSettingsAsync(original);
        var loaded = await client.LoadSettingsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(loaded.WindowWidth, Is.EqualTo(1920));
            Assert.That(loaded.WindowHeight, Is.EqualTo(1080));
        });
    }

    [Test]
    public void SplitSaveGameExists_false_when_either_file_missing()
    {
        using var temp = new TempDirectoryFixture();
        var client = new DesktopStorageClient(temp.Path);

        Assert.That(client.SplitSaveGameExists(), Is.False);
    }

    [Test]
    public async Task SaveSessionSaveAsync_and_SaveWorldSaveAsync_sets_SplitSaveGameExists()
    {
        using var temp = new TempDirectoryFixture();
        var client = new DesktopStorageClient(temp.Path);

        await client.SaveSessionSaveAsync(new SessionSaveDocument());
        await client.SaveWorldSaveAsync(new WorldSaveDocument());

        Assert.Multiple(() =>
        {
            Assert.That(client.SplitSaveGameExists(), Is.True);
            Assert.That(File.Exists(Path.Combine(temp.Path, "savegame-session.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(temp.Path, "savegame-world.json")), Is.True);
            Assert.That(Directory.GetFiles(temp.Path, "*.tmp"), Is.Empty);
        });
    }
}
