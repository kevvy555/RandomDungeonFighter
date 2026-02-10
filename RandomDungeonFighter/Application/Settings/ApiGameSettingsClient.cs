using System.Net.Http.Json;
using RandomDungeonFighter.DAL.Models.Settings;

namespace RandomDungeonFighter.Application.Settings;

public sealed class ApiGameSettingsClient
{
    private readonly HttpClient _http;

    public ApiGameSettingsClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<GameSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _http.GetFromJsonAsync<GameSettings>("api/settings", cancellationToken);
        return settings ?? new GameSettings();
    }

    public Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default)
        => _http.PutAsJsonAsync("api/settings", settings, cancellationToken);
}
