using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services;

public sealed class CharacterServiceTest
{
    [Test]
    public void PickupWithoutCharacterIsRejected()
    {
        var storage = new ItemStorageService();
        var service = new CharacterService(new EmptyStore(), storage);
        var item = new ItemInstance(new SchemaVersion(1), default, EntityId.New(), EntityId.New());
        Assert.That(service.TryStorePickedUpItem(item), Is.False);
        Assert.That(storage.GetItem(item.ItemId), Is.Null);
    }

    private sealed class EmptyStore : ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
