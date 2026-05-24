using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.GraphicsEngine.Tests.TestSupport;

internal sealed class InMemoryCharacterStore : ICharacterStore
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
