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

    [Test]
    public async Task AwaitedSelectionIsPersistedBeforePublishing()
    {
        var store = new SelectionStore();
        var service = new CharacterService(store, new ItemStorageService());
        var character = new Character { Id = EntityId.New(), Name = "Current" };
        await service.SetCurrentCharacterAsync(character);
        Assert.That(store.Document.CurrentCharacterId, Is.EqualTo(character.Id.Value));
        Assert.That(service.CurrentCharacter, Is.SameAs(character));
    }

    [Test]
    public void FailedAwaitedSelectionDoesNotReplaceCurrentCharacter()
    {
        var store = new SelectionStore { Fail = true };
        var service = new CharacterService(store, new ItemStorageService());
        var previous = new Character { Id = EntityId.New(), Name = "Previous" };
        service.SetCurrentCharacterLocal(previous);
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await service.SetCurrentCharacterAsync(new Character { Id = EntityId.New(), Name = "New" }));
        Assert.That(service.CurrentCharacter, Is.SameAs(previous));
    }

    private sealed class SelectionStore : ICharacterStore
    {
        public CharactersDocument Document { get; private set; } = new();
        public bool Fail { get; init; }
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument { CurrentCharacterId = Document.CurrentCharacterId });
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            if (Fail) throw new InvalidOperationException("Write failed");
            Document = doc;
            return Task.CompletedTask;
        }
    }

    private sealed class EmptyStore : ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
