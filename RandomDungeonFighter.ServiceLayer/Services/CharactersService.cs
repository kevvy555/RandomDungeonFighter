using RandomDungeonFighter.DAL.Abstractions.Repositories;
using RandomDungeonFighter.DAL.Models.Characters;
using RandomDungeonFighter.ServiceLayer.Abstractions.Services;

namespace RandomDungeonFighter.ServiceLayer.Services;

public sealed class CharactersService : ICharactersService
{
    private readonly ICharactersRepository _repo;

    public CharactersService(ICharactersRepository repo)
    {
        _repo = repo;
    }

    public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
        => _repo.LoadAsync(cancellationToken);

    public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        => _repo.SaveAsync(doc, cancellationToken);
}
