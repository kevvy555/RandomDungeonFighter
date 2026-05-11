using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.Stamina;

[TestFixture]
public sealed class StaminaServiceTest
{
    private StaminaService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new StaminaService();
    }

    // ── Drain ────────────────────────────────────────────────────

    [Test]
    public void Drain_reducesCurrentStamina_byAmount()
    {
        var stats = MakeStats(current: 100.0, max: 100.0, regen: 0);
        var result = _sut.Drain(stats, 30.0);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(70.0).Within(1e-10));
        Assert.That(result.Drained, Is.EqualTo(30.0).Within(1e-10));
        Assert.That(result.Remaining, Is.EqualTo(70.0).Within(1e-10));
    }

    [Test]
    public void Drain_clampsToZero_whenAmountExceedsCurrentStamina()
    {
        var stats = MakeStats(current: 20.0, max: 100.0, regen: 0);
        var result = _sut.Drain(stats, 50.0);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(0.0).Within(1e-10));
        Assert.That(result.Drained, Is.EqualTo(20.0).Within(1e-10));
        Assert.That(result.Remaining, Is.EqualTo(0.0).Within(1e-10));
    }

    [Test]
    public void Drain_returnsExhaustedTrue_whenStaminaReachesZero()
    {
        var stats = MakeStats(current: 10.0, max: 100.0, regen: 0);
        var result = _sut.Drain(stats, 10.0);

        Assert.That(result.Exhausted, Is.True);
    }

    [Test]
    public void Drain_returnsExhaustedFalse_whenStaminaRemains()
    {
        var stats = MakeStats(current: 50.0, max: 100.0, regen: 0);
        var result = _sut.Drain(stats, 10.0);

        Assert.That(result.Exhausted, Is.False);
    }

    [Test]
    public void Drain_negativeAmount_treatedAsZero_noChange()
    {
        var stats = MakeStats(current: 50.0, max: 100.0, regen: 0);
        var result = _sut.Drain(stats, -5.0);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(50.0).Within(1e-10));
        Assert.That(result.Drained, Is.EqualTo(0.0).Within(1e-10));
    }

    // ── Regenerate ───────────────────────────────────────────────

    [Test]
    public void Regenerate_increasesCurrentStamina_byRateTimesDelta()
    {
        var stats = MakeStats(current: 40.0, max: 100.0, regen: 10.0);
        var result = _sut.Regenerate(stats, deltaSeconds: 2.0);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(60.0).Within(1e-10));
        Assert.That(result.Regenerated, Is.EqualTo(20.0).Within(1e-10));
        Assert.That(result.Current, Is.EqualTo(60.0).Within(1e-10));
    }

    [Test]
    public void Regenerate_clampsAtMax()
    {
        var stats = MakeStats(current: 95.0, max: 100.0, regen: 10.0);
        var result = _sut.Regenerate(stats, deltaSeconds: 10.0);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(100.0).Within(1e-10));
        Assert.That(result.Current, Is.EqualTo(100.0).Within(1e-10));
    }

    [Test]
    public void Regenerate_negativeDelta_treatedAsZero_noChange()
    {
        var stats = MakeStats(current: 50.0, max: 100.0, regen: 10.0);
        var result = _sut.Regenerate(stats, deltaSeconds: -1.0);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(50.0).Within(1e-10));
        Assert.That(result.Regenerated, Is.EqualTo(0.0).Within(1e-10));
    }

    // ── CanAfford ────────────────────────────────────────────────

    [Test]
    public void CanAfford_returnsTrue_whenStaminaSufficient()
    {
        var stats = MakeStats(current: 50.0, max: 100.0, regen: 0);
        Assert.That(_sut.CanAfford(stats, 50.0), Is.True);
    }

    [Test]
    public void CanAfford_returnsFalse_whenStaminaInsufficient()
    {
        var stats = MakeStats(current: 20.0, max: 100.0, regen: 0);
        Assert.That(_sut.CanAfford(stats, 30.0), Is.False);
    }

    [Test]
    public void CanAfford_negativeAmount_alwaysTrue()
    {
        var stats = MakeStats(current: 0.0, max: 100.0, regen: 0);
        Assert.That(_sut.CanAfford(stats, -10.0), Is.True);
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static MinimalCreatureStats MakeStats(double current, double max, double regen)
    {
        var id = EntityId.New();
        return new MinimalCreatureStats(id)
        {
            StaminaCurrent = current,
            StaminaMax = max,
            StaminaRegenPerSecond = regen
        };
    }
}
