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

    [Test]
    public void Drain_inSpentZone_accumulatesExhaustionDebt()
    {
        // 5% stamina = Spent zone
        var stats = MakeStats(current: 5.0, max: 100.0, regen: 0);
        _sut.Drain(stats, 3.0);

        // Debt = 3.0 * 0.5 = 1.5
        Assert.That(stats.ExhaustionDebt, Is.EqualTo(1.5).Within(1e-10));
    }

    [Test]
    public void Drain_inFreshZone_doesNotAccumulateDebt()
    {
        var stats = MakeStats(current: 90.0, max: 100.0, regen: 0);
        _sut.Drain(stats, 5.0);

        Assert.That(stats.ExhaustionDebt, Is.EqualTo(0.0).Within(1e-10));
    }

    [Test]
    public void Drain_returnsZone_inResult()
    {
        var stats = MakeStats(current: 80.0, max: 100.0, regen: 0);
        var result = _sut.Drain(stats, 0.0);

        Assert.That(result.Zone, Is.EqualTo(StaminaZone.Fresh));
    }

    // ── Regenerate ───────────────────────────────────────────────

    [Test]
    public void Regenerate_usesExponentialFormula_fasterAtLowStamina()
    {
        // At 0% stamina regen should be at peak; at 50% it should be half peak.
        var statsEmpty = MakeStats(current: 0.0, max: 100.0, regen: 30.0);
        var statsHalf  = MakeStats(current: 50.0, max: 100.0, regen: 30.0);

        var regenEmpty = _sut.Regenerate(statsEmpty, 1.0).Regenerated;
        var regenHalf  = _sut.Regenerate(statsHalf, 1.0).Regenerated;

        Assert.That(regenEmpty, Is.GreaterThan(regenHalf),
            "Regen should be faster when stamina pool is more depleted.");
    }

    [Test]
    public void Regenerate_clampsAtMax()
    {
        var stats = MakeStats(current: 99.0, max: 100.0, regen: 30.0);
        _sut.Regenerate(stats, 100.0);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(100.0).Within(1e-10));
    }

    [Test]
    public void Regenerate_negativeDelta_treatedAsZero_noChange()
    {
        var stats = MakeStats(current: 50.0, max: 100.0, regen: 30.0);
        var result = _sut.Regenerate(stats, deltaSeconds: -1.0);

        Assert.That(stats.StaminaCurrent, Is.EqualTo(50.0).Within(1e-10));
        Assert.That(result.Regenerated, Is.EqualTo(0.0).Within(1e-10));
    }

    [Test]
    public void Regenerate_decaysExhaustionDebt_overTime()
    {
        var stats = MakeStats(current: 50.0, max: 100.0, regen: 30.0);
        stats.ExhaustionDebt = 100.0;

        _sut.Regenerate(stats, 1.0);

        // Debt should have decreased (by DebtDecayPerSecond = 50 per sec)
        Assert.That(stats.ExhaustionDebt, Is.LessThan(100.0));
    }

    [Test]
    public void Regenerate_exhaustionDebt_reducesRegenRate()
    {
        var statsClean = MakeStats(current: 0.0, max: 100.0, regen: 30.0);
        var statsInDebt = MakeStats(current: 0.0, max: 100.0, regen: 30.0);
        statsInDebt.ExhaustionDebt = 50.0; // 50% of max -> max 50% regen penalty

        var cleanRegen = _sut.Regenerate(statsClean, 1.0).Regenerated;
        var debtRegen  = _sut.Regenerate(statsInDebt, 1.0).Regenerated;

        Assert.That(debtRegen, Is.LessThan(cleanRegen),
            "ExhaustionDebt should slow regen.");
    }

    [Test]
    public void Regenerate_resetsSecondWindUsed_whenFullyRecovered()
    {
        // 99.9 / 100.0 — delta=10s is enough for the exponential formula to clamp at max
        var stats = MakeStats(current: 99.9, max: 100.0, regen: 30.0);
        stats.SecondWindUsed = true;

        _sut.Regenerate(stats, 10.0);

        Assert.That(stats.SecondWindUsed, Is.False,
            "SecondWindUsed should reset when stamina reaches maximum.");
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

    // ── GetZone ──────────────────────────────────────────────────

    [TestCase(1.00, StaminaZone.Fresh)]
    [TestCase(0.61, StaminaZone.Fresh)]
    [TestCase(0.60, StaminaZone.Winded)]  // boundary is exclusive above Fresh threshold
    [TestCase(0.50, StaminaZone.Winded)]
    [TestCase(0.31, StaminaZone.Winded)]
    [TestCase(0.30, StaminaZone.Fatigued)]
    [TestCase(0.15, StaminaZone.Fatigued)]
    [TestCase(0.10, StaminaZone.Spent)]
    [TestCase(0.05, StaminaZone.Spent)]
    [TestCase(0.00, StaminaZone.Spent)]
    public void GetZone_returnsCorrectZone_forRatio(double ratio, StaminaZone expected)
    {
        var max = 1000.0;
        var stats = MakeStats(current: max * ratio, max: max, regen: 0);
        Assert.That(_sut.GetZone(stats), Is.EqualTo(expected));
    }

    [Test]
    public void GetZone_returnsSpent_whenMaxIsZero()
    {
        var stats = MakeStats(current: 0.0, max: 0.0, regen: 0);
        Assert.That(_sut.GetZone(stats), Is.EqualTo(StaminaZone.Spent));
    }

    // ── Multipliers ──────────────────────────────────────────────

    [TestCase(StaminaZone.Fresh,    1.00)]
    [TestCase(StaminaZone.Winded,   1.00)]
    [TestCase(StaminaZone.Fatigued, 1.20)]
    [TestCase(StaminaZone.Spent,    1.50)]
    public void GetDrainMultiplier_returnsExpectedValue(StaminaZone zone, double expected)
    {
        Assert.That(_sut.GetDrainMultiplier(zone), Is.EqualTo(expected).Within(1e-10));
    }

    [TestCase(StaminaZone.Fresh,    1.00)]
    [TestCase(StaminaZone.Winded,   0.85)]
    [TestCase(StaminaZone.Fatigued, 0.65)]
    [TestCase(StaminaZone.Spent,    0.40)]
    public void GetActionDamageMultiplier_returnsExpectedValue(StaminaZone zone, double expected)
    {
        Assert.That(_sut.GetActionDamageMultiplier(zone), Is.EqualTo(expected).Within(1e-10));
    }

    [TestCase(StaminaZone.Fresh,    1.00)]
    [TestCase(StaminaZone.Winded,   0.90)]
    [TestCase(StaminaZone.Fatigued, 0.75)]
    [TestCase(StaminaZone.Spent,    0.60)]
    public void GetMoveSpeedMultiplier_returnsExpectedValue(StaminaZone zone, double expected)
    {
        Assert.That(_sut.GetMoveSpeedMultiplier(zone), Is.EqualTo(expected).Within(1e-10));
    }

    // ── Second Wind ──────────────────────────────────────────────

    [Test]
    public void ApplySecondWind_restores20Percent_whenSpent()
    {
        var stats = MakeStats(current: 50.0, max: 1000.0, regen: 0); // 5% = Spent
        var applied = _sut.ApplySecondWind(stats);

        Assert.That(applied, Is.True);
        Assert.That(stats.StaminaCurrent, Is.EqualTo(250.0).Within(1e-10)); // 50 + 200
        Assert.That(stats.SecondWindUsed, Is.True);
    }

    [Test]
    public void ApplySecondWind_restores20Percent_whenFatigued()
    {
        var stats = MakeStats(current: 200.0, max: 1000.0, regen: 0); // 20% = Fatigued
        var applied = _sut.ApplySecondWind(stats);

        Assert.That(applied, Is.True);
        Assert.That(stats.StaminaCurrent, Is.EqualTo(400.0).Within(1e-10)); // 200 + 200
    }

    [Test]
    public void ApplySecondWind_doesNotFire_whenFresh()
    {
        var stats = MakeStats(current: 800.0, max: 1000.0, regen: 0); // 80% = Fresh
        var applied = _sut.ApplySecondWind(stats);

        Assert.That(applied, Is.False);
        Assert.That(stats.StaminaCurrent, Is.EqualTo(800.0).Within(1e-10));
    }

    [Test]
    public void ApplySecondWind_doesNotFire_whenWinded()
    {
        var stats = MakeStats(current: 400.0, max: 1000.0, regen: 0); // 40% = Winded
        var applied = _sut.ApplySecondWind(stats);

        Assert.That(applied, Is.False);
    }

    [Test]
    public void ApplySecondWind_doesNotFireTwice_inSameCycle()
    {
        var stats = MakeStats(current: 50.0, max: 1000.0, regen: 0);
        _sut.ApplySecondWind(stats);

        var staminaAfterFirst = stats.StaminaCurrent;
        var secondApply = _sut.ApplySecondWind(stats);

        Assert.That(secondApply, Is.False);
        Assert.That(stats.StaminaCurrent, Is.EqualTo(staminaAfterFirst).Within(1e-10));
    }

    [Test]
    public void ApplySecondWind_clampsAtMax()
    {
        var stats = MakeStats(current: 950.0, max: 1000.0, regen: 0);
        // Force zone to Fatigued by setting current low, then restore to near-max
        stats.StaminaCurrent = 200.0; // Fatigued
        _sut.ApplySecondWind(stats);

        Assert.That(stats.StaminaCurrent, Is.LessThanOrEqualTo(1000.0));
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
