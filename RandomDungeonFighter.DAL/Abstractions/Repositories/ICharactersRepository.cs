using RandomDungeonFighter.DAL.Models.Characters;

namespace RandomDungeonFighter.DAL.Abstractions.Repositories;

public interface ICharactersRepository
{
    Task<CharactersDocument> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default);
}
