using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

namespace RandomDungeonFighter.Godot.Tests.Creatures;

public sealed class FootContactAlignmentTest
{
    [TestCase(-.8f, -.2f)]
    [TestCase(-1.2f, .2f)]
    [TestCase(-1f, 0f)]
    public void AlignsLowestPlantedFootToCollisionEnvelope(float lowest, float expected)
    {
        Assert.That(FootContactAlignment.Offset(new[] { lowest, lowest + .1f }, 2), Is.EqualTo(expected).Within(.0001f));
    }

    [Test]
    public void MissingAndInvalidFeetDoNotMoveVisual()
    {
        Assert.That(FootContactAlignment.Offset(Array.Empty<float>(), 2), Is.Zero);
        Assert.That(FootContactAlignment.Offset(new[] { float.NaN }, 2), Is.Zero);
    }
}
