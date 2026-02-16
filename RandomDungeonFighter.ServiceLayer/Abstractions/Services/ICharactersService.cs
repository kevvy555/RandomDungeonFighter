using RandomDungeonFighter.DAL.Models.Characters;

namespace RandomDungeonFighter.ServiceLayer.Abstractions.Services;

public interface ICharactersService
{
    Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default);
}
