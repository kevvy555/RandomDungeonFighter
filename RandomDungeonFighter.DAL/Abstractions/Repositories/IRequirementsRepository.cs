using RandomDungeonFighter.DAL.Models.Requirements;

namespace RandomDungeonFighter.DAL.Abstractions.Repositories;

public interface IRequirementsRepository
{
    Task<RequirementsDocument> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(RequirementsDocument doc, CancellationToken cancellationToken = default);
    Task RestoreSeedAsync(CancellationToken cancellationToken = default);
}
