using System.Net.Http;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Application.Requirements;
using RandomDungeonFighter.Application.Settings;

namespace RandomDungeonFighter.Desktop.Api;

public sealed class DesktopApiClient
{
    public DesktopApiClient(HttpClient http)
    {
        RequirementsStore = new ApiRequirementsStore(http);
        CharacterStore = new ApiCharacterStore(http);
        GameSettings = new ApiGameSettingsClient(http);
    }

    public IRequirementsStore RequirementsStore { get; }

    public ICharacterStore CharacterStore { get; }

    public ApiGameSettingsClient GameSettings { get; }
}
