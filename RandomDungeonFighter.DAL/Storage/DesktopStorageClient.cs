using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;

namespace RandomDungeonFighter.DAL.Storage;

/// <summary>
/// Local file-based storage client for desktop game.
/// Stores character data, items, and game settings in JSON files in the AppData directory.
/// </summary>
public sealed class DesktopStorageClient
{
    private readonly string _appDataPath;
    private readonly SemaphoreSlim _characterGate = new(1, 1);
    private readonly SemaphoreSlim _itemGate = new(1, 1);
    private readonly SemaphoreSlim _settingsGate = new(1, 1);
    private readonly SemaphoreSlim _presetsGate = new(1, 1);
    private readonly SemaphoreSlim _saveGameGate = new(1, 1);
    private readonly SemaphoreSlim _sessionSaveGate = new(1, 1);
    private readonly SemaphoreSlim _worldSaveGate = new(1, 1);
    private readonly SemaphoreSlim _saveBundleGate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private string CharacterFilePath => Path.Combine(_appDataPath, "characters.json");
    private string ItemsFilePath => Path.Combine(_appDataPath, "items.json");
    private string SettingsFilePath => Path.Combine(_appDataPath, "settings.json");
    private string PresetsFilePath => Path.Combine(_appDataPath, "dungeon_presets.json");
    private string SaveGameFilePath => Path.Combine(_appDataPath, "savegame.json");
    private string SessionSaveFilePath => Path.Combine(_appDataPath, "savegame-session.json");
    private string WorldSaveFilePath => Path.Combine(_appDataPath, "savegame-world.json");
    private string SaveBundleManifestFilePath => Path.Combine(_appDataPath, "savegame-manifest.json");

    /// <summary>Path to the species JSON data subfolder.</summary>
    public string SpeciesDataPath => Path.Combine(_appDataPath, "species");

    public DesktopStorageClient()
        : this(null)
    {
    }

    /// <param name="appDataRoot">
    /// Optional root directory for storage files. When null, uses
    /// %AppData%/RandomDungeonFighter (production default).
    /// </param>
    public DesktopStorageClient(string? appDataRoot)
    {
        _appDataPath = appDataRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RandomDungeonFighter");

        EnsureStorageDirectory();
    }

    private void EnsureStorageDirectory()
    {
        if (!Directory.Exists(_appDataPath))
        {
            Directory.CreateDirectory(_appDataPath);
        }

        var speciesDir = SpeciesDataPath;
        if (!Directory.Exists(speciesDir))
        {
            Directory.CreateDirectory(speciesDir);
        }
    }

    // ========== Character Storage ==========

    public async Task<CharactersDocument> LoadCharactersAsync(CancellationToken cancellationToken = default)
    {
        await _characterGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(CharacterFilePath))
                return new CharactersDocument();

            await using var stream = File.OpenRead(CharacterFilePath);
            return (await JsonSerializer.DeserializeAsync<CharactersDocument>(stream, JsonOptions, cancellationToken).ConfigureAwait(false))
                   ?? new CharactersDocument();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading characters: {ex.Message}");
            return new CharactersDocument();
        }
        finally
        {
            _characterGate.Release();
        }
    }

    public async Task SaveCharactersAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
    {
        await _characterGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureStorageDirectory();
            await using var stream = File.Create(CharacterFilePath);
            await JsonSerializer.SerializeAsync(stream, doc, JsonOptions, cancellationToken).ConfigureAwait(false);
            System.Diagnostics.Debug.WriteLine($"Characters saved to {CharacterFilePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving characters: {ex.Message}");
            throw;
        }
        finally
        {
            _characterGate.Release();
        }
    }

    // ========== Items Storage ==========

    public async Task<ItemsDocument> LoadItemsAsync(CancellationToken cancellationToken = default)
    {
        await _itemGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(ItemsFilePath))
                return new ItemsDocument();

            await using var stream = File.OpenRead(ItemsFilePath);
            return (await JsonSerializer.DeserializeAsync<ItemsDocument>(stream, JsonOptions, cancellationToken).ConfigureAwait(false))
                   ?? new ItemsDocument();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading items: {ex.Message}");
            return new ItemsDocument();
        }
        finally
        {
            _itemGate.Release();
        }
    }

    public async Task SaveItemsAsync(ItemsDocument doc, CancellationToken cancellationToken = default)
    {
        await _itemGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureStorageDirectory();
            await using var stream = File.Create(ItemsFilePath);
            await JsonSerializer.SerializeAsync(stream, doc, JsonOptions, cancellationToken).ConfigureAwait(false);
            System.Diagnostics.Debug.WriteLine($"Items saved to {ItemsFilePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving items: {ex.Message}");
            throw;
        }
        finally
        {
            _itemGate.Release();
        }
    }

    // ========== Game Settings Storage ==========

    private async Task WriteSettingsFileAsync(GameSettings settings, CancellationToken cancellationToken = default)
    {
        EnsureStorageDirectory();
        await using var stream = File.Create(SettingsFilePath);
        await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, cancellationToken).ConfigureAwait(false);
    }

    public async Task<GameSettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
    {
        await _settingsGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                var defaultSettings = new GameSettings();
                await WriteSettingsFileAsync(defaultSettings, cancellationToken).ConfigureAwait(false);
                System.Diagnostics.Debug.WriteLine($"Settings saved to {SettingsFilePath}");
                return defaultSettings;
            }

            await using var stream = File.OpenRead(SettingsFilePath);
            return (await JsonSerializer.DeserializeAsync<GameSettings>(stream, JsonOptions, cancellationToken).ConfigureAwait(false))
                   ?? new GameSettings();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading settings: {ex.Message}");
            return new GameSettings();
        }
        finally
        {
            _settingsGate.Release();
        }
    }

    public async Task SaveSettingsAsync(GameSettings settings, CancellationToken cancellationToken = default)
    {
        await _settingsGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await WriteSettingsFileAsync(settings, cancellationToken).ConfigureAwait(false);
            System.Diagnostics.Debug.WriteLine($"Settings saved to {SettingsFilePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving settings: {ex.Message}");
            throw;
        }
        finally
        {
            _settingsGate.Release();
        }
    }

    // ========== Dungeon Generation Presets Storage ==========

    public async Task<DungeonPresetsDocument> LoadPresetsAsync(CancellationToken cancellationToken = default)
    {
        await _presetsGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(PresetsFilePath))
                return new DungeonPresetsDocument();

            await using var stream = File.OpenRead(PresetsFilePath);
            return (await JsonSerializer.DeserializeAsync<DungeonPresetsDocument>(stream, JsonOptions, cancellationToken).ConfigureAwait(false))
                   ?? new DungeonPresetsDocument();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading presets: {ex.Message}");
            return new DungeonPresetsDocument();
        }
        finally
        {
            _presetsGate.Release();
        }
    }

    public async Task SavePresetsAsync(DungeonPresetsDocument doc, CancellationToken cancellationToken = default)
    {
        await _presetsGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureStorageDirectory();
            await using var stream = File.Create(PresetsFilePath);
            await JsonSerializer.SerializeAsync(stream, doc, JsonOptions, cancellationToken).ConfigureAwait(false);
            System.Diagnostics.Debug.WriteLine($"Presets saved to {PresetsFilePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving presets: {ex.Message}");
            throw;
        }
        finally
        {
            _presetsGate.Release();
        }
    }

    // ========== Save Game Storage ==========

    public bool SaveGameExists() => File.Exists(SaveGameFilePath);

    public async Task<SaveGameDocument?> LoadSaveGameAsync(CancellationToken cancellationToken = default)
    {
        await _saveGameGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(SaveGameFilePath))
                return null;

            await using var stream = File.OpenRead(SaveGameFilePath);
            return await JsonSerializer.DeserializeAsync<SaveGameDocument>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading save game: {ex.Message}");
            return null;
        }
        finally
        {
            _saveGameGate.Release();
        }
    }

    public async Task SaveSaveGameAsync(SaveGameDocument doc, CancellationToken cancellationToken = default)
    {
        await _saveGameGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureStorageDirectory();
            await using var stream = File.Create(SaveGameFilePath);
            await JsonSerializer.SerializeAsync(stream, doc, JsonOptions, cancellationToken).ConfigureAwait(false);
            System.Diagnostics.Debug.WriteLine($"Save game saved to {SaveGameFilePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving save game: {ex.Message}");
            throw;
        }
        finally
        {
            _saveGameGate.Release();
        }
    }

    // ========== Split Save Game Storage ==========

    /// <summary>Returns true when a valid split save bundle is available.</summary>
    public bool SplitSaveGameExists()
    {
        if (File.Exists(SaveBundleManifestFilePath))
            return ValidateManifestOnDisk() is not null;

        return File.Exists(SessionSaveFilePath) && File.Exists(WorldSaveFilePath);
    }

    /// <summary>
    /// Loads a validated split save pair. Returns null when the bundle is incomplete or corrupt.
    /// </summary>
    public async Task<(SessionSaveDocument Session, WorldSaveDocument World)?> TryLoadValidSplitSaveAsync(
        CancellationToken cancellationToken = default)
    {
        if (!SplitSaveGameExists())
            return null;

        var sessionDoc = await LoadSessionSaveAsync(cancellationToken);
        var worldDoc = await LoadWorldSaveAsync(cancellationToken);
        if (sessionDoc is null || worldDoc is null)
            return null;

        if (File.Exists(SaveBundleManifestFilePath))
        {
            var manifest = await LoadSaveBundleManifestAsync(cancellationToken);
            if (manifest is null || !ValidateManifestMatchesFiles(manifest))
                return null;
        }

        return (sessionDoc, worldDoc);
    }

    /// <summary>
    /// Returns true when both split save files exist on disk (manifest may be missing or invalid).
    /// </summary>
    public bool SplitSaveFilesExist()
        => File.Exists(SessionSaveFilePath) && File.Exists(WorldSaveFilePath);

    /// <summary>
    /// Loads session and world documents when both files exist, without requiring a valid manifest.
    /// Used when the manifest is corrupt but the split pair may still be loadable.
    /// </summary>
    public async Task<(SessionSaveDocument Session, WorldSaveDocument World)?> TryLoadSplitSavePairAsync(
        CancellationToken cancellationToken = default)
    {
        if (!SplitSaveFilesExist())
            return null;

        var sessionDoc = await LoadSessionSaveAsync(cancellationToken);
        var worldDoc = await LoadWorldSaveAsync(cancellationToken);
        if (sessionDoc is null || worldDoc is null)
            return null;

        return (sessionDoc, worldDoc);
    }

    /// <summary>
    /// Writes session and world documents as one published generation (manifest written last).
    /// </summary>
    public async Task SaveSessionBundleAsync(
        SessionSaveDocument sessionDoc,
        WorldSaveDocument worldDoc,
        CancellationToken cancellationToken = default)
    {
        await _saveBundleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureStorageDirectory();

            var sessionTemp = SessionSaveFilePath + ".tmp";
            var worldTemp = WorldSaveFilePath + ".tmp";

            await WriteJsonToPathAsync(sessionTemp, sessionDoc, cancellationToken);
            await WriteJsonToPathAsync(worldTemp, worldDoc, cancellationToken);

            var sessionInfo = new FileInfo(sessionTemp);
            var worldInfo = new FileInfo(worldTemp);
            if (!sessionInfo.Exists || !worldInfo.Exists)
                throw new IOException("Split save temp files were not created.");

            await using (var sessionStream = File.OpenRead(sessionTemp))
            {
                _ = await JsonSerializer.DeserializeAsync<SessionSaveDocument>(sessionStream, JsonOptions, cancellationToken)
                    ?? throw new InvalidDataException("Session save temp file failed validation.");
            }

            await using (var worldStream = File.OpenRead(worldTemp))
            {
                _ = await JsonSerializer.DeserializeAsync<WorldSaveDocument>(worldStream, JsonOptions, cancellationToken)
                    ?? throw new InvalidDataException("World save temp file failed validation.");
            }

            File.Move(sessionTemp, SessionSaveFilePath, overwrite: true);
            File.Move(worldTemp, WorldSaveFilePath, overwrite: true);

            var manifest = new SaveBundleManifest
            {
                GenerationId = Guid.NewGuid(),
                CreatedUtc = DateTime.UtcNow,
                SessionByteLength = new FileInfo(SessionSaveFilePath).Length,
                WorldByteLength = new FileInfo(WorldSaveFilePath).Length,
            };

            await WriteAtomicAsync(SaveBundleManifestFilePath, manifest, cancellationToken);
            ArchiveLegacySaveGameIfPresent();
            System.Diagnostics.Debug.WriteLine($"Save bundle published generation {manifest.GenerationId}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving session bundle: {ex.Message}");
            throw;
        }
        finally
        {
            _saveBundleGate.Release();
        }
    }

    private void ArchiveLegacySaveGameIfPresent()
    {
        if (!File.Exists(SaveGameFilePath))
            return;

        var archivePath = SaveGameFilePath + ".legacy";
        try
        {
            File.Move(SaveGameFilePath, archivePath, overwrite: true);
            System.Diagnostics.Debug.WriteLine($"Archived legacy save to {archivePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not archive legacy savegame.json: {ex.Message}");
        }
    }

    public async Task<SessionSaveDocument?> LoadSessionSaveAsync(CancellationToken cancellationToken = default)
    {
        await _sessionSaveGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(SessionSaveFilePath))
                return null;

            await using var stream = File.OpenRead(SessionSaveFilePath);
            return await JsonSerializer.DeserializeAsync<SessionSaveDocument>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading session save: {ex.Message}");
            return null;
        }
        finally
        {
            _sessionSaveGate.Release();
        }
    }

    public async Task SaveSessionSaveAsync(SessionSaveDocument doc, CancellationToken cancellationToken = default)
    {
        await _sessionSaveGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureStorageDirectory();
            await WriteAtomicAsync(SessionSaveFilePath, doc, cancellationToken);
            System.Diagnostics.Debug.WriteLine($"Session save saved to {SessionSaveFilePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving session save: {ex.Message}");
            throw;
        }
        finally
        {
            _sessionSaveGate.Release();
        }
    }

    public async Task<WorldSaveDocument?> LoadWorldSaveAsync(CancellationToken cancellationToken = default)
    {
        await _worldSaveGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(WorldSaveFilePath))
                return null;

            await using var stream = File.OpenRead(WorldSaveFilePath);
            return await JsonSerializer.DeserializeAsync<WorldSaveDocument>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading world save: {ex.Message}");
            return null;
        }
        finally
        {
            _worldSaveGate.Release();
        }
    }

    public async Task SaveWorldSaveAsync(WorldSaveDocument doc, CancellationToken cancellationToken = default)
    {
        await _worldSaveGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureStorageDirectory();
            await WriteAtomicAsync(WorldSaveFilePath, doc, cancellationToken);
            System.Diagnostics.Debug.WriteLine($"World save saved to {WorldSaveFilePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving world save: {ex.Message}");
            throw;
        }
        finally
        {
            _worldSaveGate.Release();
        }
    }

    // ========== Atomic Write Helpers ==========

    /// <summary>
    /// Writes JSON to a temp file then renames to the target path, preventing
    /// corruption if the process crashes mid-write.
    /// </summary>
    private static async Task WriteAtomicAsync<T>(string targetPath, T document, CancellationToken cancellationToken)
    {
        string tempPath = targetPath + ".tmp";
        await WriteJsonToPathAsync(tempPath, document, cancellationToken);
        File.Move(tempPath, targetPath, overwrite: true);
    }

    private static async Task WriteJsonToPathAsync<T>(string path, T document, CancellationToken cancellationToken)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, document, JsonOptions, cancellationToken).ConfigureAwait(false);
    }

    private async Task<SaveBundleManifest?> LoadSaveBundleManifestAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(SaveBundleManifestFilePath))
            return null;

        await using var stream = File.OpenRead(SaveBundleManifestFilePath);
        return await JsonSerializer.DeserializeAsync<SaveBundleManifest>(stream, JsonOptions, cancellationToken);
    }

    private SaveBundleManifest? ValidateManifestOnDisk()
    {
        try
        {
            if (!File.Exists(SaveBundleManifestFilePath))
                return null;

            var json = File.ReadAllText(SaveBundleManifestFilePath);
            var manifest = JsonSerializer.Deserialize<SaveBundleManifest>(json, JsonOptions);
            return manifest is not null && ValidateManifestMatchesFiles(manifest) ? manifest : null;
        }
        catch
        {
            return null;
        }
    }

    private bool ValidateManifestMatchesFiles(SaveBundleManifest manifest)
    {
        if (!File.Exists(SessionSaveFilePath) || !File.Exists(WorldSaveFilePath))
            return false;

        var sessionLen = new FileInfo(SessionSaveFilePath).Length;
        var worldLen = new FileInfo(WorldSaveFilePath).Length;
        return sessionLen == manifest.SessionByteLength && worldLen == manifest.WorldByteLength;
    }
}
