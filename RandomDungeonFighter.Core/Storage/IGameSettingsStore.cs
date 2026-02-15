using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.Core.Models;

namespace RandomDungeonFighter.Core.Storage;

public interface IGameSettingsStore
{
    Task<GameSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default);
    GameSettings GetCached();
    void UpdateCache(GameSettings settings);
}
