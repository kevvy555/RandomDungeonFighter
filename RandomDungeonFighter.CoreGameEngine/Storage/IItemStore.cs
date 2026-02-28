using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Storage;

public interface IItemStore
{
    Task<ItemsDocument> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ItemsDocument doc, CancellationToken cancellationToken = default);
}
