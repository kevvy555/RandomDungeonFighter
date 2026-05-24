using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Support;

/// <summary>
/// Creates pipeline-started <see cref="GameSession"/> instances for controller and persistence tests.
/// </summary>
public static class GameSessionTestFactory
{
    public static async Task<GameSession> CreatePipelineSessionAsync(int seed = 42042)
    {
        var pipeline = new GameStartPipeline(CreateCharacterService());
        var controller = new GenerationController();
        var request = controller.BuildGameStartRequest(EntityId.New(), seed);
        return await pipeline.ExecuteAsync(request);
    }

    public static CharacterService CreateCharacterService()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        return new CharacterService(store, itemStorage);
    }
}
