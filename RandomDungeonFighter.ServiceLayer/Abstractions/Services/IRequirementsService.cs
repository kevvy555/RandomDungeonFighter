using RandomDungeonFighter.DAL.Models.Requirements;

namespace RandomDungeonFighter.ServiceLayer.Abstractions.Services;

public interface IRequirementsService
{
    Task<RequirementsDocument> GetAsync(CancellationToken cancellationToken = default);
}
