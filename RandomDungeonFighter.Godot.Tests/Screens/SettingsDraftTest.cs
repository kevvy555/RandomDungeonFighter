using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.Godot.UI.Screens;

namespace RandomDungeonFighter.Godot.Tests.Screens;

public sealed class SettingsDraftTest
{
    [Test]
    public void LegacySettingsUseWindowFallbackAndRetainOtherSettings()
    {
        var original = new GameSettings { DungeonTileSize = 64, ScrapCleanupGameSeconds = 42 };
        original.GameTimeSettings.GameTimeMultiplier = 8;
        var draft = SettingsDraft.From(original, 1440, 900) with { Master = .5f, Fullscreen = false };
        var result = draft.Apply(original);
        Assert.That(result.DisplayWidth, Is.EqualTo(1440));
        Assert.That(result.MasterVolume, Is.EqualTo(.5f));
        Assert.That(result.DungeonTileSize, Is.EqualTo(64));
        Assert.That(result.ScrapCleanupGameSeconds, Is.EqualTo(42));
        Assert.That(result.GameTimeSettings.GameTimeMultiplier, Is.EqualTo(8));
        Assert.That(original.MasterVolume, Is.EqualTo(.8f));
    }

    [TestCase(-.1f)]
    [TestCase(1.1f)]
    public void InvalidVolumeIsRejected(float volume)
    {
        var original = new GameSettings();
        var draft = SettingsDraft.From(original, 1440, 900) with { Effects = volume };
        Assert.Throws<ArgumentOutOfRangeException>(() => draft.Apply(original));
    }
}
