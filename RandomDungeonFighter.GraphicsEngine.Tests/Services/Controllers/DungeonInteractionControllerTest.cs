using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

/// <summary>
/// Tests for <see cref="DungeonInteractionController"/>.
/// Full instantiation requires MonoGame/Nez infrastructure (GPU + content pipeline), so these tests
/// verify constants and configuration values that have game-design significance.
/// </summary>
[TestFixture]
public sealed class DungeonInteractionControllerTest
{
    [Test]
    public void Door_click_dig_cooldown_is_positive()
    {
        // A positive cooldown prevents the player immediately swinging through a door after clicking it.
        Assert.That(DungeonInteractionController.DoorClickDigCooldown, Is.GreaterThan(0f));
    }

    [Test]
    public void Door_click_dig_cooldown_is_quarter_second()
    {
        Assert.That(DungeonInteractionController.DoorClickDigCooldown, Is.EqualTo(0.25f));
    }

    [Test]
    public void Door_click_dig_cooldown_is_less_than_one_second()
    {
        // A cooldown >= 1 second would feel sluggish — acts as a design guard.
        Assert.That(DungeonInteractionController.DoorClickDigCooldown, Is.LessThan(1f));
    }
}
