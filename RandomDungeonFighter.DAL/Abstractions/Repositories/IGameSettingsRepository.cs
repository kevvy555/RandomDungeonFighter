using RandomDungeonFighter.DAL.Models.Settings;

namespace RandomDungeonFighter.DAL.Abstractions.Repositories;

public interface IGameSettingsRepository
{
    Task<GameSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default);
}
