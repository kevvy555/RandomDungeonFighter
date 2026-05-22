using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.Characters;

[TestFixture]
public sealed class CharacterServiceTest
{
    private sealed class InMemoryCharacterStore : ICharacterStore
    {
        private CharactersDocument _doc = new();

        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_doc);

        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            _doc = doc;
            return Task.CompletedTask;
        }
    }

    [Test]
    public async Task RestoreCurrentCharacterAsync_selects_persisted_id()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        var defs = StubDefinitions.CreateStore();
        var heroId = EntityId.New();
        var hero = new Character
        {
            Id = heroId,
            Name = "Hero",
            Kind = CharacterKind.Player,
        };
        var doc = new CharactersDocument
        {
            CurrentCharacterId = heroId.Value,
            Characters = [hero.ToDto()],
        };
        await store.SaveAsync(doc);

        var service = new CharacterService(store, itemStorage, defs);
        await service.RestoreCurrentCharacterAsync();

        Assert.That(service.GetCurrentCharacter()?.Id, Is.EqualTo(heroId));
    }

    [Test]
    public void GetInventoryItems_returns_stored_owned_items()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        var character = new Character { Id = EntityId.New(), Name = "Miner", Kind = CharacterKind.Player };
        var item = MakeItem(character.Id);
        itemStorage.StoreItem(item);
        character.AddOwnedItem(item.ItemId);

        var service = new CharacterService(store, itemStorage);
        service.SetCurrentCharacterLocal(character);

        var items = service.GetInventoryItems(character);

        Assert.That(items, Has.Count.EqualTo(1));
        Assert.That(items[0].ItemId, Is.EqualTo(item.ItemId));
    }

    [Test]
    public void StoreItemForCurrentCharacter_without_container_stores_item_and_ownership()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        var character = new Character { Id = EntityId.New(), Name = "Miner", Kind = CharacterKind.Player };
        var service = new CharacterService(store, itemStorage);
        service.SetCurrentCharacterLocal(character);

        var item = MakeItem(character.Id);
        var ok = service.StoreItemForCurrentCharacter(item);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.False, "Character without a container cannot complete container placement.");
            Assert.That(character.OwnedItemIds, Does.Contain(item.ItemId));
            Assert.That(itemStorage.GetItem(item.ItemId), Is.SameAs(item));
            Assert.That(item.OwnerCharacterId, Is.EqualTo(character.Id));
        });
    }

    private static ItemInstance MakeItem(EntityId owner)
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root)
        {
            OwnerCharacterId = owner,
        };
        item.Parts[root] = new ItemPartComponent(
            root,
            new DefinitionId("struct_haft_small"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.2,
            height: 0.1,
            depth: 0.05);
        return item;
    }
}
