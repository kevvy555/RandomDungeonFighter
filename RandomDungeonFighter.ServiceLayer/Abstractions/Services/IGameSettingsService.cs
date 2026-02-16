using RandomDungeonFighter.DAL.Models.Settings;

namespace RandomDungeonFighter.ServiceLayer.Abstractions.Services;

public interface IGameSettingsService
{
    Task<GameSettings> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default);
}
