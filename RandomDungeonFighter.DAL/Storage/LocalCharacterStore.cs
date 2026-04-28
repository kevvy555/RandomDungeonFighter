using System;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.DAL.Storage;

/// <summary>
/// Local file-based implementation of ICharacterStore for the desktop game.
/// Persists character data to the user's AppData directory.
/// </summary>
public sealed class LocalCharacterStore : ICharacterStore
{
    private readonly DesktopStorageClient _storage;

    public LocalCharacterStore(DesktopStorageClient storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    public async Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
    {
        return await _storage.LoadCharactersAsync(cancellationToken);
    }

    public async Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
    {
        await _storage.SaveCharactersAsync(doc, cancellationToken);
    }
}
