using System.Threading;
using System.Threading.Tasks;

namespace RandomDungeonFighter.Desktop.Models;

public interface ICharacterStore
{
    Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default);
}
