using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.DAL.Storage;
using RandomDungeonFighter.DAL.Tests.Support;

namespace RandomDungeonFighter.DAL.Tests.Storage;

[TestFixture]
public sealed class LocalCharacterStoreTest
{
    [Test]
    public async Task GetAsync_and_SaveAsync_delegate_to_desktop_client()
    {
        using var temp = new TempDirectoryFixture();
        var store = new LocalCharacterStore(new DesktopStorageClient(temp.Path));
        var doc = new CharactersDocument
        {
            Characters = [new CharacterDto { CharacterId = Guid.NewGuid().ToString(), Name = "Stored" }]
        };

        await store.SaveAsync(doc);
        var loaded = await store.GetAsync();

        Assert.That(loaded.Characters[0].Name, Is.EqualTo("Stored"));
    }
}
