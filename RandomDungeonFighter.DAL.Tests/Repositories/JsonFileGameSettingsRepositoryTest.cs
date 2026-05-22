using RandomDungeonFighter.DAL.Models.Settings;
using RandomDungeonFighter.DAL.Repositories;
using RandomDungeonFighter.DAL.Tests.Support;

namespace RandomDungeonFighter.DAL.Tests.Repositories;

[TestFixture]
public sealed class JsonFileGameSettingsRepositoryTest
{
    [Test]
    public async Task LoadAsync_missing_file_seeds_defaults()
    {
        using var temp = new TempDirectoryFixture();
        var repo = new JsonFileGameSettingsRepository(temp.Path);

        var settings = await repo.LoadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(settings.DungeonTileSize, Is.EqualTo(40));
            Assert.That(File.Exists(Path.Combine(DalTestPaths.AppDataFolder(temp.Path), "settings.json")), Is.True);
        });
    }

    [Test]
    public async Task SaveAsync_round_trips_custom_values()
    {
        using var temp = new TempDirectoryFixture();
        var repo = new JsonFileGameSettingsRepository(temp.Path);
        var original = new GameSettings { DungeonTileSize = 64, PlayerSpeedPerSecond = 0.5 };

        await repo.SaveAsync(original);
        var loaded = await repo.LoadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(loaded.DungeonTileSize, Is.EqualTo(64));
            Assert.That(loaded.PlayerSpeedPerSecond, Is.EqualTo(0.5));
        });
    }

}
