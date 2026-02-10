using System.Text;
using System.Text.Json;
using RandomDungeonFighter.DAL.Abstractions.Repositories;
using RandomDungeonFighter.DAL.Models.Requirements;

namespace RandomDungeonFighter.DAL.Repositories;

public sealed class JsonFileRequirementsRepository : IRequirementsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _solutionRootPath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonFileRequirementsRepository(string solutionRootPath)
    {
        _solutionRootPath = solutionRootPath;
    }

    public async Task RestoreSeedAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var path = GetStorePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var seeded = new RequirementsDocument();
            await SaveInternalAsync(path, seeded, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<RequirementsDocument> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var path = GetStorePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            if (!File.Exists(path))
            {
                var seeded = new RequirementsDocument();
                await SaveInternalAsync(path, seeded, cancellationToken);
                return seeded;
            }

            await using var stream = File.OpenRead(path);
            var doc = await JsonSerializer.DeserializeAsync<RequirementsDocument>(stream, JsonOptions, cancellationToken);
            return doc ?? new RequirementsDocument();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(RequirementsDocument doc, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var path = GetStorePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await SaveInternalAsync(path, doc, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private static async Task SaveInternalAsync(string path, RequirementsDocument doc, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(doc, JsonOptions);
        var tmp = path + ".tmp";
        await File.WriteAllTextAsync(tmp, json, Encoding.UTF8, cancellationToken);
        File.Copy(tmp, path, overwrite: true);
        File.Delete(tmp);
    }

    private string GetStorePath()
    {
        return Path.Combine(_solutionRootPath, "RandomDungeonFighter.DAL", "App_Data", "requirements.json");
    }
}
