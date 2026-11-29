using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class DungeonFrameMaintenanceTest
{
    [Test]
    public void SwingCooldownBlocksBothResourceRegenerationPaths()
    {
        var character = new Character
        {
            StaminaCurrent = 10, StaminaMax = 100, StaminaRegenPerSecond = 5,
            LifeforceCurrent = 10, LifeforceMax = 100, LifeforceRegenPerSecond = 2,
            Essence = 20
        };
        var maintenance = new DungeonFrameMaintenance();

        maintenance.RegenerateAfterSwing(character, 0.1f, 1f);
        Assert.That(character.StaminaCurrent, Is.EqualTo(10));
        Assert.That(character.LifeforceCurrent, Is.EqualTo(10));

        maintenance.RegenerateAfterSwing(character, 0f, 1f);
        Assert.That(character.StaminaCurrent, Is.EqualTo(15));
        Assert.That(character.LifeforceCurrent, Is.EqualTo(12));
        Assert.That(character.Essence, Is.EqualTo(18));
    }

    [Test]
    public void DeathTimersUseScaledGameTimeNotRealDelta()
    {
        var creature = new Character();
        var clock = new GameTimeService(new GameTimeSettings { GameTimeMultiplier = 10 });
        var timers = new DeathTimerService();
        var timer = new DeathTimer { RemainingGameSeconds = 15, Cause = "Test" };
        timers.AddTimer(creature, timer);
        var maintenance = new DungeonFrameMaintenance();
        clock.Update(1);
        maintenance.CompleteFrame(clock, timers, null, null, new[] { creature }, null, null);
        Assert.That(timer.RemainingGameSeconds, Is.EqualTo(5));
        clock.Update(1);
        maintenance.CompleteFrame(clock, timers, null, null, new[] { creature }, null, null);
        Assert.That(creature.DeathState!.IsDead, Is.True);
    }
}
