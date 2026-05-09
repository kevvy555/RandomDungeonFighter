using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Storage;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;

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
