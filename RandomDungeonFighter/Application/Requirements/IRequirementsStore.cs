namespace RandomDungeonFighter.Application.Requirements;

public interface IRequirementsStore
{
    Task<RequirementsDocument> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(RequirementsDocument doc, CancellationToken cancellationToken = default);
}
