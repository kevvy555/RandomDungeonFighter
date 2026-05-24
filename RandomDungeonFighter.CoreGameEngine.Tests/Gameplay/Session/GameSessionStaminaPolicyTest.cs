using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionStaminaPolicyTest
{
    private StaminaService _stamina = null!;

    [SetUp]
    public void SetUp() => _stamina = new StaminaService();

    [Test]
    public void DrainStaminaForMovement_walk_resets_idle_timer_and_drains()
    {
        var stats = MakeStats(stamina: 100, max: 100, carry: 0, maxCarry: 100);
        var idle = 5f;

        GameSessionStaminaPolicy.DrainStaminaForMovement(stats, _stamina, ref idle, 1f, speedMultiplier: 1f);

        Assert.That(idle, Is.EqualTo(0f));
        Assert.That(stats.StaminaCurrent, Is.LessThan(100.0));
    }

    [Test]
    public void DrainStaminaForMovement_run_drains_more_than_walk()
    {
        var walkStats = MakeStats(stamina: 100, max: 100, carry: 0, maxCarry: 100);
        var runStats = MakeStats(stamina: 100, max: 100, carry: 0, maxCarry: 100);
        var idleWalk = 0f;
        var idleRun = 0f;

        GameSessionStaminaPolicy.DrainStaminaForMovement(walkStats, _stamina, ref idleWalk, 1f, 1f);
        GameSessionStaminaPolicy.DrainStaminaForMovement(runStats, _stamina, ref idleRun, 1f, GameSessionStaminaPolicy.RunSpeedMultiplier);

        Assert.That(runStats.StaminaCurrent, Is.LessThan(walkStats.StaminaCurrent));
    }

    [Test]
    public void DrainStaminaForMovement_heavy_encumbrance_increases_drain()
    {
        var light = MakeStats(stamina: 100, max: 100, carry: 0, maxCarry: 100);
        var heavy = MakeStats(stamina: 100, max: 100, carry: 90, maxCarry: 100);
        var idleL = 0f;
        var idleH = 0f;

        GameSessionStaminaPolicy.DrainStaminaForMovement(light, _stamina, ref idleL, 1f, 1f);
        GameSessionStaminaPolicy.DrainStaminaForMovement(heavy, _stamina, ref idleH, 1f, 1f);

        Assert.That(heavy.StaminaCurrent, Is.LessThan(light.StaminaCurrent));
    }

    [Test]
    public void ConsumeStaminaForPlayerMelee_drains_configured_cost()
    {
        var stats = MakeStats(stamina: 50, max: 100, carry: 0, maxCarry: 100);
        var idle = 2f;

        GameSessionStaminaPolicy.ConsumeStaminaForPlayerMelee(stats, _stamina, ref idle);

        Assert.That(idle, Is.EqualTo(0f));
        Assert.That(stats.StaminaCurrent, Is.EqualTo(40.0).Within(1e-6));
    }

    [Test]
    public void DrainStaminaForMining_drains_with_encumbrance()
    {
        var stats = MakeStats(stamina: 100, max: 100, carry: 50, maxCarry: 100);
        var idle = 1f;

        GameSessionStaminaPolicy.DrainStaminaForMining(stats, _stamina, ref idle, 2f);

        Assert.That(idle, Is.EqualTo(0f));
        Assert.That(stats.StaminaCurrent, Is.LessThan(100.0));
    }

    [Test]
    public void RegenStamina_restores_stamina_and_lifeforce()
    {
        var creature = new CreatureEntity
        {
            StaminaCurrent = 10,
            StaminaMax = 100,
            StaminaRegenPerSecond = 50,
            LifeforceCurrent = 10,
            LifeforceMax = 100,
            LifeforceRegenPerSecond = 5,
            Essence = 100
        };

        GameSessionStaminaPolicy.RegenStamina(creature, _stamina, 1f);

        Assert.That(creature.StaminaCurrent, Is.GreaterThan(10.0));
        Assert.That(creature.LifeforceCurrent, Is.GreaterThan(10.0));
    }

    [Test]
    public void TryApplySecondWind_when_idle_long_enough_in_fatigued_zone_applies_burst()
    {
        var stats = MakeStats(stamina: 25, max: 100, carry: 0, maxCarry: 100);
        var idle = 0f;

        GameSessionStaminaPolicy.TryApplySecondWind(stats, _stamina, ref idle, GameSessionStaminaPolicy.SecondWindIdleThreshold + 0.1f);

        Assert.That(stats.StaminaCurrent, Is.GreaterThan(25.0));
        Assert.That(idle, Is.EqualTo(0f));
    }

    [Test]
    public void TryApplySecondWind_when_not_idle_long_enough_does_nothing()
    {
        var stats = MakeStats(stamina: 40, max: 100, carry: 0, maxCarry: 100);
        var idle = 1f;
        var before = stats.StaminaCurrent;

        GameSessionStaminaPolicy.TryApplySecondWind(stats, _stamina, ref idle, 1f);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(before).Within(1e-6));
        Assert.That(idle, Is.EqualTo(1f));
    }

    private static MinimalCreatureStats MakeStats(double stamina, double max, double carry, double maxCarry)
    {
        return new MinimalCreatureStats(EntityId.New())
        {
            StaminaCurrent = stamina,
            StaminaMax = max,
            StaminaRegenPerSecond = 0,
            CurrentCarryMass = carry,
            MaxCarryMass = maxCarry
        };
    }
}
