using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.Persistence;

[TestFixture]
public sealed class GameSaveServiceItemFlushTest
{
    [Test]
    public async Task SaveAllAsync_FailsWhenItemStoreThrows()
    {
        var characterService = new CharacterService(new InMemoryCharacterStore(), new ItemStorageService(new FailingItemStore()));
        characterService.SetCurrentCharacter(new Character { Id = EntityId.New(), Name = "Test" });

        var saveService = new GameSaveService(
            characterService,
            saveSessionBundle: (_, _, _) => Task.CompletedTask);

        var session = await CreateMinimalSessionAsync();
        var result = await saveService.SaveAllAsync(session);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Errors, Has.Some.Contains("Items save failed"));
    }

    private static async Task<GameSession> CreateMinimalSessionAsync()
    {
        var pipeline = new GameStartPipeline(new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()));
        var request = new GenerationController().BuildGameStartRequest(EntityId.New(), 12345);
        return await pipeline.ExecuteAsync(request);
    }

    private sealed class FailingItemStore : IItemStore
    {
        public Task<ItemsDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new ItemsDocument());

        public Task SaveAsync(ItemsDocument doc, CancellationToken cancellationToken = default)
            => throw new IOException("Simulated item write failure");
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
}
