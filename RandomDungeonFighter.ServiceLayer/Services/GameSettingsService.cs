using RandomDungeonFighter.DAL.Abstractions.Repositories;
using RandomDungeonFighter.DAL.Models.Settings;
using RandomDungeonFighter.ServiceLayer.Abstractions.Services;

namespace RandomDungeonFighter.ServiceLayer.Services;

public sealed class GameSettingsService : IGameSettingsService
{
    private readonly IGameSettingsRepository _repo;

    public GameSettingsService(IGameSettingsRepository repo)
    {
        _repo = repo;
    }

    public Task<GameSettings> GetAsync(CancellationToken cancellationToken = default)
        => _repo.LoadAsync(cancellationToken);

    public Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default)
        => _repo.SaveAsync(settings, cancellationToken);
}
