using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class GameAppController
{
    private readonly IGameSettingsStore _settingsStore;

    public GameAppController(CharacterService characterService, IGameSettingsStore settingsStore)
    {
        Flow = new GameFlowController(characterService);
        _settingsStore = settingsStore;
    }

    public GameFlowController Flow { get; }

    public Task InitializeAsync(CancellationToken cancellationToken = default)
        => _settingsStore.LoadAsync(cancellationToken);

    public Task PersistAsync(CancellationToken cancellationToken = default)
        => _settingsStore.SaveAsync(_settingsStore.GetCached(), cancellationToken);
}
