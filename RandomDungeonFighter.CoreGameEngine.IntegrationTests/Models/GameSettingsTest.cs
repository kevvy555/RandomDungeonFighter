using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests;

/// <summary>Tests for <see cref="GameSettings"/> (mirrors Core path Models/GameSettings.cs).</summary>
[TestFixture]
public sealed class GameSettingsTest
{
    [Test]
    public void NormalizeWindowSize_LeavesValidDimensionsUnchanged()
    {
        var s = new GameSettings { WindowWidth = 1280, WindowHeight = 720 };
        s.NormalizeWindowSize();
        Assert.That(s.WindowWidth, Is.EqualTo(1280));
        Assert.That(s.WindowHeight, Is.EqualTo(720));
    }

    [Test]
    public void NormalizeWindowSize_ReplacesZeroFromDeserializationWithDefaultWindow()
    {
        var s = new GameSettings { WindowWidth = 0, WindowHeight = 0 };
        s.NormalizeWindowSize();
        Assert.That(s.WindowWidth, Is.EqualTo(1920));
        Assert.That(s.WindowHeight, Is.EqualTo(1000));
    }

    [Test]
    public void NormalizeWindowSize_ReplacesBelowMinimum()
    {
        var s = new GameSettings { WindowWidth = 320, WindowHeight = 200 };
        s.NormalizeWindowSize(minWidth: 640, minHeight: 360);
        Assert.That(s.WindowWidth, Is.EqualTo(1920));
        Assert.That(s.WindowHeight, Is.EqualTo(1000));
    }
}
