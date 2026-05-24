using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes;

[TestFixture]
public sealed class GameBootstrapPolicyExpandedTest
{
    [Test]
    public void ShouldReseedDefinitions_when_materials_empty() =>
        Assert.That(
            GameBootstrapPolicy.ShouldReseedDefinitions(new GameDefinitionsDocument(), new GameDefinitionsDocument()),
            Is.True);

    [Test]
    public void ComputeCenteredWindowPosition_centers_window()
    {
        var p = GameBootstrapPolicy.ComputeCenteredWindowPosition(1920, 1080, 800, 600);
        Assert.That(p.X, Is.EqualTo(560));
        Assert.That(p.Y, Is.EqualTo(240));
    }

    [TestCase(1.5f, 1f)]
    [TestCase(-1f, 0f)]
    public void ClampVolume(float input, float expected) =>
        Assert.That(GameBootstrapPolicy.ClampVolume(input), Is.EqualTo(expected));
}
