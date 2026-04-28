using System;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.DAL.Storage;

/// <summary>
/// Local file-based implementation of IItemStore for the desktop game.
/// Persists item data to the user's AppData directory.
/// </summary>
public sealed class LocalItemStore : IItemStore
{
    private readonly DesktopStorageClient _storage;

    public LocalItemStore(DesktopStorageClient storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    public async Task<ItemsDocument> GetAsync(CancellationToken cancellationToken = default)
    {
        return await _storage.LoadItemsAsync(cancellationToken);
    }

    public async Task SaveAsync(ItemsDocument doc, CancellationToken cancellationToken = default)
    {
        await _storage.SaveItemsAsync(doc, cancellationToken);
    }
}
