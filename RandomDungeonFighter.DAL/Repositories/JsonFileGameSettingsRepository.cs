using System.Text;
using System.Text.Json;
using RandomDungeonFighter.DAL.Abstractions.Repositories;
using RandomDungeonFighter.DAL.Models.Settings;

namespace RandomDungeonFighter.DAL.Repositories;

public sealed class JsonFileGameSettingsRepository : IGameSettingsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonFileGameSettingsRepository(string solutionRootPath)
    {
        _filePath = Path.Combine(solutionRootPath, "RandomDungeonFighter.DAL", "App_Data", "settings.json");
    }

    public async Task<GameSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

            if (!File.Exists(_filePath))
            {
                var seeded = new GameSettings();
                await SaveInternalAsync(seeded, cancellationToken);
                return seeded;
            }

            await using var stream = File.OpenRead(_filePath);
            var settings = await JsonSerializer.DeserializeAsync<GameSettings>(stream, JsonOptions, cancellationToken);
            return settings ?? new GameSettings();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            await SaveInternalAsync(settings, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task SaveInternalAsync(GameSettings settings, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        var tmp = _filePath + ".tmp";
        await File.WriteAllTextAsync(tmp, json, Encoding.UTF8, cancellationToken);
        File.Copy(tmp, _filePath, overwrite: true);
        File.Delete(tmp);
    }
}
