using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.Core.Models;

namespace RandomDungeonFighter.Core.Storage;

public interface ICharacterStore
{
    Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default);
}
