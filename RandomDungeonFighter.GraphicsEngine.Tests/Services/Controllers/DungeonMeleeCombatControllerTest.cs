using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

/// <summary>
/// Tests for <see cref="DungeonMeleeCombatController"/>.
/// Full instantiation requires MonoGame/Nez infrastructure (GPU + content pipeline), so these tests
/// verify constants and design invariants that have game-balance significance.
/// Behavioural tests (swing motion, hit resolution, stamina drain) are covered by integration tests
/// as they require a fully initialised game session.
/// </summary>
[TestFixture]
public sealed class DungeonMeleeCombatControllerTest
{
    [Test]
    public void Player_melee_base_recovery_is_positive()
    {
        // A zero or negative recovery would allow unlimited attack rate.
        Assert.That(DungeonMeleeCombatController.PlayerMeleeBaseRecoverySeconds, Is.GreaterThan(0f));
    }

    [Test]
    public void Player_melee_base_recovery_is_less_than_one_second()
    {
        // A recovery >= 1 second would make combat feel sluggish — acts as a design guard.
        Assert.That(DungeonMeleeCombatController.PlayerMeleeBaseRecoverySeconds, Is.LessThan(1f));
    }

    [Test]
    public void Player_melee_base_recovery_is_at_most_half_a_second()
    {
        // Ensures the recovery window stays within a responsive combat feel (<=0.5s).
        Assert.That(DungeonMeleeCombatController.PlayerMeleeBaseRecoverySeconds, Is.LessThanOrEqualTo(0.5f));
    }

    [Test]
    public void Unarmed_character_cannot_begin_melee_without_natural_attack_source()
    {
        var character = new Character { IsActive = true };
        Assert.That(
            PlayerMeleeSwingEligibility.HasWeaponOrNaturalAttack(
                character,
                NullPlayerNaturalMeleeAttackSource.Instance),
            Is.False);
    }
}
