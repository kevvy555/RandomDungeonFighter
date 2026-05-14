using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

/// <summary>
/// Tests for <see cref="DungeonInteractionController"/>.
/// Full instantiation requires MonoGame/Nez infrastructure (GPU + content pipeline), so these tests
/// verify constants and configuration values that have game-design significance.
/// Behavioural tests for the extracted private methods (ProcessUndergroundMode, ProcessSurfaceMode,
/// ProcessFreeRoamMode, DispatchMiningOrCombat, ProcessPickup) are covered by integration tests,
/// as they require a fully initialised <see cref="RandomDungeonFighter.CoreGameEngine.Gameplay.Session.GameSessionController"/>.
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

    [Test]
    public void Door_click_dig_cooldown_is_shorter_than_typical_swing_interval()
    {
        // The cooldown must be shorter than a normal mining swing interval so it does not
        // block the player from mining immediately after opening a door.
        // A full swing interval is at most 1 second; the cooldown should be a fraction of that.
        Assert.That(DungeonInteractionController.DoorClickDigCooldown, Is.LessThan(0.5f));
    }
}
