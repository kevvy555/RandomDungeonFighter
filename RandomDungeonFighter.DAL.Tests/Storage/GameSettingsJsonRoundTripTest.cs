using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.DAL.Tests.Storage;

/// <summary>
/// Same JSON options as <see cref="RandomDungeonFighter.DAL.Storage.DesktopStorageClient"/> for settings.
/// </summary>
[TestFixture]
public sealed class GameSettingsJsonRoundTripTest
{
    [Test]
    public void WebSerializer_RoundTripsWindowDimensions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        var original = new GameSettings { WindowWidth = 2560, WindowHeight = 1340 };
        var json = JsonSerializer.Serialize(original, options);
        var roundTrip = JsonSerializer.Deserialize<GameSettings>(json, options);
        Assert.Multiple(() =>
        {
            Assert.That(roundTrip, Is.Not.Null);
            Assert.That(roundTrip!.WindowWidth, Is.EqualTo(2560));
            Assert.That(roundTrip.WindowHeight, Is.EqualTo(1340));
        });
    }
}
