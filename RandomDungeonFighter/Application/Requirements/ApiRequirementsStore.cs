using System.Net.Http.Json;

namespace RandomDungeonFighter.Application.Requirements;

public sealed class ApiRequirementsStore : IRequirementsStore
{
    private readonly HttpClient _http;

    public ApiRequirementsStore(HttpClient http)
    {
        _http = http;
    }

    public async Task<RequirementsDocument> LoadAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _http.GetFromJsonAsync<RequirementsDocument>("api/requirements", cancellationToken);
        return doc ?? new RequirementsDocument();
    }

    public Task SaveAsync(RequirementsDocument doc, CancellationToken cancellationToken = default)
    {
        // Existing UI expects changes to persist; forward to API.
        return _http.PutAsJsonAsync("api/requirements", doc, cancellationToken);
    }
}
