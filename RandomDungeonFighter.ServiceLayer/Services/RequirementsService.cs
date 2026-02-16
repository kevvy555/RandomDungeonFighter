using RandomDungeonFighter.DAL.Abstractions.Repositories;
using RandomDungeonFighter.DAL.Models.Requirements;
using RandomDungeonFighter.ServiceLayer.Abstractions.Services;

namespace RandomDungeonFighter.ServiceLayer.Services;

public sealed class RequirementsService : IRequirementsService
{
    private readonly IRequirementsRepository _repo;

    public RequirementsService(IRequirementsRepository repo)
    {
        _repo = repo;
    }

    public Task<RequirementsDocument> GetAsync(CancellationToken cancellationToken = default)
        => _repo.LoadAsync(cancellationToken);
}
