using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

/// <summary>
/// Tests for <see cref="DungeonPlayerAttackState"/>.
/// Verifies initial state and mutability contract of the attack bundle.
/// </summary>
[TestFixture]
public sealed class DungeonPlayerAttackStateTest
{
    private DungeonPlayerAttackState _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new DungeonPlayerAttackState();

    [Test]
    public void SelectedSwing_DefaultsToFirstInCycle()
    {
        Assert.That(_sut.SelectedSwing, Is.EqualTo(PlayerSwingCatalog.FirstInCycle));
    }

    [Test]
    public void AttackRunner_InitiallyNull()
    {
        Assert.That(_sut.AttackRunner, Is.Null);
    }

    [Test]
    public void RecoveryRemaining_InitiallyZero()
    {
        Assert.That(_sut.RecoveryRemaining, Is.EqualTo(0f));
    }

    [Test]
    public void SwingAnim_NotNull()
    {
        Assert.That(_sut.SwingAnim, Is.Not.Null);
    }

    [Test]
    public void MonsterSwingRng_NotNull()
    {
        Assert.That(_sut.MonsterSwingRng, Is.Not.Null);
    }

    [Test]
    public void SelectedSwing_CanBeChanged()
    {
        _sut.SelectedSwing = PlayerSwingKind.CombatWhirl;
        Assert.That(_sut.SelectedSwing, Is.EqualTo(PlayerSwingKind.CombatWhirl));
    }

    [Test]
    public void RecoveryRemaining_CanBeSet()
    {
        _sut.RecoveryRemaining = 0.35f;
        Assert.That(_sut.RecoveryRemaining, Is.EqualTo(0.35f).Within(0.0001f));
    }

    [Test]
    public void AttackRunner_CanBeSetToNull()
    {
        _sut.AttackRunner = null;
        Assert.That(_sut.AttackRunner, Is.Null);
    }

    [Test]
    public void SwingAnim_IsInitiallyInactive()
    {
        // A freshly created SwingAnimState should not be in an active swing.
        Assert.That(_sut.SwingAnim.IsActive, Is.False);
    }

    [Test]
    public void MonsterSwingRng_ProducesDifferentValuesOverTime()
    {
        // Validate the RNG is functional — two calls should not always produce the same value.
        var results = Enumerable.Range(0, 10).Select(_ => _sut.MonsterSwingRng.Next(1000)).ToList();
        Assert.That(results.Distinct().Count(), Is.GreaterThan(1));
    }
}
