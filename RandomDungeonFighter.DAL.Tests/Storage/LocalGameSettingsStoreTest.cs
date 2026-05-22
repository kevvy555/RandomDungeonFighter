using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.DAL.Storage;
using RandomDungeonFighter.DAL.Tests.Support;

namespace RandomDungeonFighter.DAL.Tests.Storage;

[TestFixture]
public sealed class LocalGameSettingsStoreTest
{
    [Test]
    public void GetCached_before_load_returns_default_settings()
    {
        using var temp = new TempDirectoryFixture();
        var store = new LocalGameSettingsStore(new DesktopStorageClient(temp.Path));

        var cached = store.GetCached();

        Assert.That(cached, Is.Not.Null);
    }

    [Test]
    public async Task LoadAsync_and_SaveAsync_persist_and_cache()
    {
        using var temp = new TempDirectoryFixture();
        var store = new LocalGameSettingsStore(new DesktopStorageClient(temp.Path));
        var settings = new GameSettings { WindowWidth = 1280, WindowHeight = 720 };

        await store.SaveAsync(settings);
        store.UpdateCache(new GameSettings { WindowWidth = 999 });
        var reloaded = await store.LoadAsync();

        Assert.That(reloaded.WindowWidth, Is.EqualTo(1280));
        Assert.That(store.GetCached().WindowWidth, Is.EqualTo(1280));
    }
}
