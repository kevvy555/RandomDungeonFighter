using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Storage;

public interface ICharacterStore
{
    Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default);
}
