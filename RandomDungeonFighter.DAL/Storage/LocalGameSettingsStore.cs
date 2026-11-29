using System;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.DAL.Storage;

/// <summary>
/// Local file-based implementation for game settings storage.
/// Persists game settings to the user's AppData directory.
/// </summary>
public sealed class LocalGameSettingsStore : IGameSettingsStore
{
    private readonly DesktopStorageClient _storage;
    private GameSettings? _cachedSettings;

    public LocalGameSettingsStore(DesktopStorageClient storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    /// <summary>
    /// Load game settings from local storage.
    /// </summary>
    public async Task<GameSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        _cachedSettings = await _storage.LoadSettingsAsync(cancellationToken);
        return _cachedSettings;
    }

    /// <summary>
    /// Save game settings to local storage.
    /// </summary>
    public async Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default)
    {
        await _storage.SaveSettingsAsync(settings, cancellationToken);
        _cachedSettings = settings;
    }

    /// <summary>
    /// Get cached settings without async I/O (useful during gameplay).
    /// </summary>
    public GameSettings GetCached()
    {
        return _cachedSettings ?? new GameSettings();
    }

    /// <summary>
    /// Update cached settings without persisting immediately.
    /// Call SaveAsync to persist changes.
    /// </summary>
    public void UpdateCache(GameSettings settings)
    {
        _cachedSettings = settings;
    }
}
