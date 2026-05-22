using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Time;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.Time;

[TestFixture]
public sealed class GameTimeServiceTest
{
    [Test]
    public void Update_advances_total_seconds_by_multiplier()
    {
        var service = new GameTimeService(new GameTimeSettings { GameTimeMultiplier = 2.0 });

        service.Update(1.0);

        Assert.That(service.TotalGameSeconds, Is.EqualTo(2.0).Within(0.001));
        Assert.That(service.DeltaGameTime, Is.EqualTo(2.0).Within(0.001));
    }

    [Test]
    public void Update_when_paused_does_not_advance()
    {
        var service = new GameTimeService(new GameTimeSettings { GameTimeMultiplier = 1.0 });
        service.IsPaused = true;

        service.Update(5.0);

        Assert.That(service.TotalGameSeconds, Is.EqualTo(0));
        Assert.That(service.DeltaGameTime, Is.EqualTo(0));
    }

    [Test]
    public void HasElapsed_returns_true_after_required_game_days()
    {
        var service = new GameTimeService(new GameTimeSettings { GameTimeMultiplier = 86400.0 });
        service.Update(1.0);

        Assert.That(service.HasElapsed(0, 1.0), Is.True);
    }
}
