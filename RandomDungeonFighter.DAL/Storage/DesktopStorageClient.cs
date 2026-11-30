using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;

namespace RandomDungeonFighter.DAL.Storage;

/// <summary>
/// Local file-based storage client for desktop game.
/// Stores character data, items, and game settings in JSON files in the AppData directory.
/// </summary>
public sealed class DesktopStorageClient
{
    private readonly string _appDataPath;
    private readonly bool _failOnReadError;
    private readonly SemaphoreSlim _characterGate = new(1, 1);
    private readonly SemaphoreSlim _itemGate = new(1, 1);
    private readonly SemaphoreSlim _settingsGate = new(1, 1);
    private readonly SemaphoreSlim _presetsGate = new(1, 1);
    private readonly SemaphoreSlim _saveGameGate = new(1, 1);
    private readonly SemaphoreSlim _sessionSaveGate = new(1, 1);
    private readonly SemaphoreSlim _worldSaveGate = new(1, 1);
    private readonly SemaphoreSlim _physicalSaveGate = new(1, 1);
    private string PhysicalSavePath=>Path.Combine(_appDataPath,"savegame-physical.json");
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

    /// <summary>Path to the species JSON data subfolder.</summary>
    public string AppDataPath => _appDataPath;

    public string SpeciesDataPath => Path.Combine(_appDataPath, "species");

    public DesktopStorageClient(string? appDataPath = null, bool failOnReadError = false)
    {
        _failOnReadError = failOnReadError;
        _appDataPath = appDataPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RandomDungeonFighter"
        );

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
                   ?? (_failOnReadError ? throw new InvalidDataException("Empty CharactersDocument JSON.") : new CharactersDocument());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading characters: {ex.Message}");
            if (_failOnReadError || ex is OperationCanceledException) throw;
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
            await WriteAtomicAsync(CharacterFilePath,doc,cancellationToken).ConfigureAwait(false);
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
                   ?? (_failOnReadError ? throw new InvalidDataException("Empty ItemsDocument JSON.") : new ItemsDocument());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading items: {ex.Message}");
            if (_failOnReadError || ex is OperationCanceledException) throw;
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
            await WriteAtomicAsync(ItemsFilePath,doc,cancellationToken).ConfigureAwait(false);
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

    public async Task<GameSettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
    {
        await _settingsGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                var defaultSettings = new GameSettings();
                // The settings gate is already held; calling SaveSettingsAsync would deadlock.
                await WriteAtomicAsync(SettingsFilePath, defaultSettings, cancellationToken).ConfigureAwait(false);
                return defaultSettings;
            }

            await using var stream = File.OpenRead(SettingsFilePath);
            return (await JsonSerializer.DeserializeAsync<GameSettings>(stream, JsonOptions, cancellationToken).ConfigureAwait(false))
                   ?? (_failOnReadError ? throw new InvalidDataException("Empty GameSettings JSON.") : new GameSettings());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading settings: {ex.Message}");
            if (_failOnReadError || ex is OperationCanceledException) throw;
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
            EnsureStorageDirectory();
            await WriteAtomicAsync(SettingsFilePath, settings, cancellationToken).ConfigureAwait(false);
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
                   ?? (_failOnReadError ? throw new InvalidDataException("Empty DungeonPresetsDocument JSON.") : new DungeonPresetsDocument());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading presets: {ex.Message}");
            if (_failOnReadError || ex is OperationCanceledException) throw;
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
            await WriteAtomicAsync(PresetsFilePath, doc, cancellationToken).ConfigureAwait(false);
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
            if (_failOnReadError || ex is OperationCanceledException) throw;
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
            await WriteAtomicAsync(SaveGameFilePath,doc,cancellationToken).ConfigureAwait(false);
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

    /// <summary>Returns true if both split save files exist.</summary>
    public bool SplitSaveGameExists() =>
        File.Exists(SessionSaveFilePath) && File.Exists(WorldSaveFilePath);

    /// <summary>Detects an interrupted split save without treating it as a new game.</summary>
    public bool HasIncompleteSplitSave() =>
        File.Exists(SessionSaveFilePath) != File.Exists(WorldSaveFilePath);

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
            if (_failOnReadError || ex is OperationCanceledException) throw;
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
            if (_failOnReadError || ex is OperationCanceledException) throw;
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

    public bool PhysicalSaveExists()=>File.Exists(PhysicalSavePath);

    public async Task<PhysicalSaveDocument?> LoadPhysicalSaveAsync(CancellationToken token=default)
    {
        await _physicalSaveGate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if(!PhysicalSaveExists())return null;
            await using var stream=File.OpenRead(PhysicalSavePath);
            return await JsonSerializer.DeserializeAsync<PhysicalSaveDocument>(stream,JsonOptions,token).ConfigureAwait(false)
                ??throw new InvalidDataException("Empty physical save.");
        }
        finally{_physicalSaveGate.Release();}
    }

    public async Task SavePhysicalAsync(PhysicalSaveDocument document,CancellationToken token=default)
    {
        ArgumentNullException.ThrowIfNull(document);
        if(document.FormatVersion!=1||document.GenerationId==Guid.Empty)
            throw new InvalidDataException("Invalid physical save generation.");
        await _physicalSaveGate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            // Never replace an unreadable committed generation with a new one.
            if(PhysicalSaveExists())
            {
                await using var previous=File.OpenRead(PhysicalSavePath);
                var existing=await JsonSerializer.DeserializeAsync<PhysicalSaveDocument>(previous,JsonOptions,token).ConfigureAwait(false);
                if(existing is null||existing.FormatVersion!=1||existing.GenerationId==Guid.Empty)
                    throw new InvalidDataException("Existing physical save is invalid; preserved.");
            }
            await WriteAtomicAsync(PhysicalSavePath,document,token).ConfigureAwait(false);
        }
        finally{_physicalSaveGate.Release();}
    }

    // ========== Atomic Write Helpers ==========

    /// <summary>
    /// Writes JSON to a temp file then renames to the target path, preventing
    /// corruption if the process crashes mid-write.
    /// </summary>
    private static async Task WriteAtomicAsync<T>(string targetPath, T document, CancellationToken cancellationToken)
    {
        string tempPath=targetPath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            await using(var stream=new FileStream(tempPath,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream,document,JsonOptions,cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk:true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempPath,targetPath,overwrite:true);
        }
        finally
        {
            if(File.Exists(tempPath))File.Delete(tempPath);
        }
    }
}
