using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Storage;

[TestFixture]
public sealed class InMemoryStoreContractTest
{
    [Test]
    public async Task Character_store_round_trip()
    {
        var store = new InMemoryCharacterStore();
        var doc = new CharactersDocument
        {
            Characters = [new CharacterDto { CharacterId = Guid.NewGuid().ToString(), Name = "A" }]
        };

        await store.SaveAsync(doc);
        var loaded = await store.GetAsync();

        Assert.That(loaded.Characters[0].Name, Is.EqualTo("A"));
    }

    [Test]
    public async Task Item_store_round_trip()
    {
        var store = new InMemoryItemStore();
        var doc = new ItemsDocument();

        await store.SaveAsync(doc);
        var loaded = await store.GetAsync();

        Assert.That(loaded.Items, Is.Empty);
    }

    [Test]
    public async Task Game_settings_store_cache_and_persist()
    {
        var store = new InMemoryGameSettingsStore();
        var settings = new GameSettings { WindowWidth = 800 };

        await store.SaveAsync(settings);

        Assert.That(store.GetCached().WindowWidth, Is.EqualTo(800));
        var loaded = await store.LoadAsync();
        Assert.That(loaded.WindowWidth, Is.EqualTo(800));
    }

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

    private sealed class InMemoryItemStore : IItemStore
    {
        private ItemsDocument _doc = new();
        public Task<ItemsDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_doc);
        public Task SaveAsync(ItemsDocument doc, CancellationToken cancellationToken = default)
        {
            _doc = doc;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryGameSettingsStore : IGameSettingsStore
    {
        private GameSettings _cached = new();
        public Task<GameSettings> LoadAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_cached);
        public Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default)
        {
            _cached = settings;
            return Task.CompletedTask;
        }
        public GameSettings GetCached() => _cached;
        public void UpdateCache(GameSettings settings) => _cached = settings;
    }
}
