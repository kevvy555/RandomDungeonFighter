using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat;

[TestFixture]
public sealed class DeathTimerServiceTest
{
    private DeathTimerService _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new DeathTimerService();

    [Test]
    public void AddTimer_creates_death_state_and_appends_timer()
    {
        var creature = CreateAliveCreature();
        var timer = new DeathTimer { Cause = "Heart failure", RemainingGameSeconds = 5.0 };

        _sut.AddTimer(creature, timer);

        Assert.That(creature.DeathState, Is.Not.Null);
        Assert.That(creature.DeathState!.ActiveTimers, Has.Count.EqualTo(1));
        Assert.That(creature.DeathState.ActiveTimers[0].Cause, Is.EqualTo("Heart failure"));
    }

    [Test]
    public void Tick_expired_timer_kills_creature()
    {
        var creature = CreateAliveCreature();
        _sut.AddTimer(creature, new DeathTimer { Cause = "Brain", RemainingGameSeconds = 1.0 });

        _sut.Tick(creature, 2.0);

        Assert.That(creature.IsDead, Is.True);
        Assert.That(creature.DeathState!.IsDead, Is.True);
        Assert.That(creature.DeathState.ActiveTimers, Is.Empty);
    }

    [Test]
    public void Tick_paused_timer_does_not_advance()
    {
        var creature = CreateAliveCreature();
        _sut.AddTimer(creature, new DeathTimer
        {
            Cause = "Lung",
            RemainingGameSeconds = 3.0,
            IsPaused = true
        });

        _sut.Tick(creature, 10.0);

        Assert.That(creature.IsDead, Is.False);
        Assert.That(creature.DeathState!.ActiveTimers[0].RemainingGameSeconds, Is.EqualTo(3.0).Within(1e-9));
    }

    [Test]
    public void PauseAll_and_ResumeAll_toggle_pause_flag()
    {
        var creature = CreateAliveCreature();
        _sut.AddTimer(creature, new DeathTimer { RemainingGameSeconds = 4.0 });
        _sut.AddTimer(creature, new DeathTimer { RemainingGameSeconds = 6.0 });

        _sut.PauseAll(creature);
        Assert.That(creature.DeathState!.ActiveTimers.All(t => t.IsPaused), Is.True);

        _sut.ResumeAll(creature);
        Assert.That(creature.DeathState.ActiveTimers.All(t => !t.IsPaused), Is.True);
    }

    [Test]
    public void Tick_no_op_when_creature_already_dead()
    {
        var creature = CreateAliveCreature();
        creature.TryCommitDeath("Prior", clearActiveDeathTimers: true);
        var healthBefore = creature.Health;

        _sut.AddTimer(creature, new DeathTimer { RemainingGameSeconds = 0.0 });
        _sut.Tick(creature, 1.0);

        Assert.That(creature.Health, Is.EqualTo(healthBefore));
    }

    private static CreatureEntity CreateAliveCreature()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        creature.SetBodyParts(new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0)
        });
        return creature;
    }
}
