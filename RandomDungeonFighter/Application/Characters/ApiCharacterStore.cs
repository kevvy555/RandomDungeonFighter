using System.Net.Http.Json;

namespace RandomDungeonFighter.Application.Characters;

public sealed class ApiCharacterStore : ICharacterStore
{
    private readonly HttpClient _http;

    public ApiCharacterStore(HttpClient http)
    {
        _http = http;
    }

    public async Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _http.GetFromJsonAsync<CharactersDocument>("api/characters", cancellationToken);
        return doc ?? new CharactersDocument();
    }

    public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        => _http.PutAsJsonAsync("api/characters", doc, cancellationToken);
}
