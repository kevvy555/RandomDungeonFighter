using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.Persistence;

[TestFixture]
public sealed class GameSaveServiceTest
{
    [Test]
    public async Task SaveAllAsync_flushes_items_and_saves_character_without_session()
    {
        var charStore = new InMemoryCharacterStore();
        var itemStore = new InMemoryItemStore();
        var itemStorage = new ItemStorageService(itemStore);
        var characterService = new CharacterService(charStore, itemStorage);
        var character = new Character { Id = EntityId.New(), Name = "Saver", Kind = CharacterKind.Player };
        characterService.SetCurrentCharacterLocal(character);
        await characterService.SaveCurrentCharacterAsync();

        var service = new GameSaveService(characterService);
        var result = await service.SaveAllAsync(session: null);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.ItemsSaved, Is.True);
            Assert.That(result.CharacterSaved, Is.True);
            Assert.That(result.SessionSaved, Is.False);
        });
    }

    [Test]
    public async Task SaveAllAsync_records_item_flush_failure()
    {
        var characterService = new CharacterService(
            new InMemoryCharacterStore(),
            new ItemStorageService(new FailingItemStore()));
        characterService.SetCurrentCharacterLocal(new Character { Id = EntityId.New(), Name = "Test" });

        var service = new GameSaveService(characterService);
        var result = await service.SaveAllAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Items save failed"));
        });
    }

    [Test]
    public void RestoreGameTime_sets_total_seconds_from_document()
    {
        var gameTime = new GameTimeService(new GameTimeSettings { GameTimeMultiplier = 1 });
        var service = new GameSaveService(
            new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()),
            gameTimeService: gameTime);

        service.RestoreGameTime(new SaveGameDocument { TotalGameSeconds = 999 });

        Assert.That(gameTime.TotalGameSeconds, Is.EqualTo(999));
    }

    private sealed class InMemoryCharacterStore : ICharacterStore
    {
        private CharactersDocument _doc = new();
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(_doc);
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            _doc = doc;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryItemStore : IItemStore
    {
        private ItemsDocument _doc = new();
        public Task<ItemsDocument> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(_doc);
        public Task SaveAsync(ItemsDocument doc, CancellationToken cancellationToken = default)
        {
            _doc = doc;
            return Task.CompletedTask;
        }
    }

    private sealed class FailingItemStore : IItemStore
    {
        public Task<ItemsDocument> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(new ItemsDocument());
        public Task SaveAsync(ItemsDocument doc, CancellationToken cancellationToken = default) =>
            throw new IOException("Simulated item write failure");
    }
}
