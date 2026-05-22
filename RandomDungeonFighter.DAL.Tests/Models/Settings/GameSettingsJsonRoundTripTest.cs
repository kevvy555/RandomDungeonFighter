using System.Text.Json;
using RandomDungeonFighter.DAL.Models.Settings;

namespace RandomDungeonFighter.DAL.Tests.Models.Settings;

/// <summary>
/// JSON options aligned with DAL repositories and <see cref="Storage.DesktopStorageClient"/>.
/// </summary>
[TestFixture]
public sealed class GameSettingsJsonRoundTripTest
{
    [Test]
    public void WebSerializer_round_trips_dal_game_settings()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        var original = new GameSettings { DungeonTileSize = 48, DungeonZoomMultiplier = 2.0 };
        var json = JsonSerializer.Serialize(original, options);
        var roundTrip = JsonSerializer.Deserialize<GameSettings>(json, options);

        Assert.Multiple(() =>
        {
            Assert.That(roundTrip, Is.Not.Null);
            Assert.That(roundTrip!.DungeonTileSize, Is.EqualTo(48));
            Assert.That(roundTrip.DungeonZoomMultiplier, Is.EqualTo(2.0));
        });
    }
}
