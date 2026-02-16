using System.Text.Json;
using RandomDungeonFighter.DAL.Abstractions.Repositories;
using RandomDungeonFighter.DAL.Models.Characters;

namespace RandomDungeonFighter.DAL.Repositories;

public sealed class JsonFileCharactersRepository : ICharactersRepository
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _filePath;
    private static readonly JsonSerializerOptions ReadJsonOptions = new(JsonSerializerDefaults.Web);

    public JsonFileCharactersRepository(string solutionRootPath)
    {
        _filePath = Path.Combine(solutionRootPath, "RandomDungeonFighter.DAL", "App_Data", "characters.json");
    }

    public async Task<CharactersDocument> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(_filePath))
                return new CharactersDocument();

            await using var stream = File.OpenRead(_filePath);
            return (await JsonSerializer.DeserializeAsync<CharactersDocument>(stream, ReadJsonOptions, cancellationToken))
                   ?? new CharactersDocument();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

            await using var stream = File.Create(_filePath);
            var writeOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                WriteIndented = true
            };
            await JsonSerializer.SerializeAsync(stream, doc, writeOptions, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }
}
