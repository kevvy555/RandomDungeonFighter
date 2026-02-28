using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Models;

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
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private string CharacterFilePath => Path.Combine(_appDataPath, "characters.json");
    private string ItemsFilePath => Path.Combine(_appDataPath, "items.json");
    private string SettingsFilePath => Path.Combine(_appDataPath, "settings.json");

    public DesktopStorageClient()
    {
        _appDataPath = Path.Combine(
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
    }

    // ========== Character Storage ==========

    public async Task<CharactersDocument> LoadCharactersAsync(CancellationToken cancellationToken = default)
    {
        await _characterGate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(CharacterFilePath))
                return new CharactersDocument();

            await using var stream = File.OpenRead(CharacterFilePath);
            return (await JsonSerializer.DeserializeAsync<CharactersDocument>(stream, JsonOptions, cancellationToken))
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
        await _characterGate.WaitAsync(cancellationToken);
        try
        {
            EnsureStorageDirectory();
            await using var stream = File.Create(CharacterFilePath);
            await JsonSerializer.SerializeAsync(stream, doc, JsonOptions, cancellationToken);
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
        await _itemGate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(ItemsFilePath))
                return new ItemsDocument();

            await using var stream = File.OpenRead(ItemsFilePath);
            return (await JsonSerializer.DeserializeAsync<ItemsDocument>(stream, JsonOptions, cancellationToken))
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
        await _itemGate.WaitAsync(cancellationToken);
        try
        {
            EnsureStorageDirectory();
            await using var stream = File.Create(ItemsFilePath);
            await JsonSerializer.SerializeAsync(stream, doc, JsonOptions, cancellationToken);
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
        await _settingsGate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                var defaultSettings = new GameSettings();
                await SaveSettingsAsync(defaultSettings, cancellationToken);
                return defaultSettings;
            }

            await using var stream = File.OpenRead(SettingsFilePath);
            return (await JsonSerializer.DeserializeAsync<GameSettings>(stream, JsonOptions, cancellationToken))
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
        await _settingsGate.WaitAsync(cancellationToken);
        try
        {
            EnsureStorageDirectory();
            await using var stream = File.Create(SettingsFilePath);
            await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, cancellationToken);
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
}
