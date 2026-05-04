using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

/// <summary>
/// Tests for <see cref="DungeonCombatPresentationController"/>.
/// Full instantiation requires MonoGame/Nez infrastructure (GPU + content pipeline), so these tests
/// verify constants and configuration values that have game-design significance.
/// </summary>
[TestFixture]
public sealed class DungeonCombatPresentationControllerTest
{
    [Test]
    public void Hit_text_lifetime_is_positive()
    {
        Assert.That(DungeonCombatPresentationController.HitTextLifetime, Is.GreaterThan(0f));
    }

    [Test]
    public void Sever_kill_text_lifetime_is_longer_than_hit_text_lifetime()
    {
        // Sever/kill events are visually significant and should display longer than regular hit numbers.
        Assert.That(DungeonCombatPresentationController.SeverKillTextLifetime,
            Is.GreaterThan(DungeonCombatPresentationController.HitTextLifetime));
    }

    [Test]
    public void Miss_text_lifetime_is_at_most_hit_text_lifetime()
    {
        // Misses are less significant than hits; they should disappear at most as fast as hit text.
        Assert.That(DungeonCombatPresentationController.MissTextLifetime,
            Is.LessThanOrEqualTo(DungeonCombatPresentationController.HitTextLifetime));
    }

    [Test]
    public void All_text_lifetimes_are_under_five_seconds()
    {
        // No combat text should linger for more than 5 seconds — acts as a design guard.
        Assert.That(DungeonCombatPresentationController.HitTextLifetime, Is.LessThan(5f));
        Assert.That(DungeonCombatPresentationController.SeverKillTextLifetime, Is.LessThan(5f));
        Assert.That(DungeonCombatPresentationController.MissTextLifetime, Is.LessThan(5f));
    }
}
