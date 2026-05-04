using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

/// <summary>
/// Tests for <see cref="DungeonMonsterController"/>.
/// Full instantiation requires MonoGame/Nez infrastructure (GPU + content pipeline), so these tests
/// verify constants and configuration values that have game-design significance.
/// </summary>
[TestFixture]
public sealed class DungeonMonsterControllerTest
{
    [Test]
    public void Footstep_distance_threshold_is_positive()
    {
        Assert.That(DungeonMonsterController.FootstepDistanceThreshold, Is.GreaterThan(0f));
    }

    [Test]
    public void Footstep_distance_threshold_is_less_than_two_tiles()
    {
        // A threshold >= 2 tiles would skip footstep sounds entirely at walking speed — acts as a design guard.
        Assert.That(DungeonMonsterController.FootstepDistanceThreshold, Is.LessThan(2f));
    }
}
