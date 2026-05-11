using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Storage;
using System.Threading;
using System.Threading.Tasks;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Flow;

[TestFixture]
public sealed class GameStartPipelineTest
{
    [TearDown]
    public void TearDown() => GameSessionStore.Clear();

    [Test]
    public async Task ExecuteAsync_produces_valid_session_with_spatial_and_dig_states()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        var characterService = new CharacterService(store, itemStorage);
        var pipeline = new GameStartPipeline(characterService);

        var controller = new GenerationController();
        var characterId = EntityId.New();
        const int seed = 42001;

        var request = controller.BuildGameStartRequest(characterId, seed);
        var session = await pipeline.ExecuteAsync(request);

        Assert.That(session, Is.Not.Null);
        Assert.That(session.CharacterId, Is.EqualTo(characterId));
        Assert.That(session.Config, Is.EqualTo(request.Config));
        Assert.That(session.Spatial, Is.Not.Null);
        Assert.That(session.SphereDigStates.Count, Is.GreaterThan(0));
        Assert.That(session.DungeonScenarios.Count, Is.GreaterThanOrEqualTo(0));
        Assert.That(session.World, Is.Not.Null);
        Assert.That(session.Map, Is.Not.Null);
    }

    [Test]
    public async Task ExecuteAsync_with_same_seed_produces_same_dig_state_count()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        var characterService = new CharacterService(store, itemStorage);
        var pipeline = new GameStartPipeline(characterService);

        var controller = new GenerationController();
        var characterId = EntityId.New();
        const int seed = 99999;

        var request = controller.BuildGameStartRequest(characterId, seed);
        var session1 = await pipeline.ExecuteAsync(request);
        var session2 = await pipeline.ExecuteAsync(request);

        Assert.That(session1.SphereDigStates.Count, Is.EqualTo(session2.SphereDigStates.Count));
        Assert.That(session1.DungeonScenarios.Count, Is.EqualTo(session2.DungeonScenarios.Count));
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
}
