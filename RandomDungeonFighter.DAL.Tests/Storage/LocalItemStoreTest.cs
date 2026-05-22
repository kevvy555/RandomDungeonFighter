using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.DAL.Storage;
using RandomDungeonFighter.DAL.Tests.Support;

namespace RandomDungeonFighter.DAL.Tests.Storage;

[TestFixture]
public sealed class LocalItemStoreTest
{
    [Test]
    public async Task GetAsync_and_SaveAsync_round_trip_items_document()
    {
        using var temp = new TempDirectoryFixture();
        var store = new LocalItemStore(new DesktopStorageClient(temp.Path));
        var doc = new ItemsDocument();

        await store.SaveAsync(doc);
        var loaded = await store.GetAsync();

        Assert.That(loaded.Items, Is.Empty);
    }
}
