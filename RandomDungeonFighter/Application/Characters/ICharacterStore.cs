namespace RandomDungeonFighter.Application.Characters;

public interface ICharacterStore
{
    Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default);
}
