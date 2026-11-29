using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class CharacterMovementDirectionTest
{
    [Test]
    public void ForwardDirectionUsesExistingClockwiseFacingConvention()
    {
        var forward = new InputState(true, false, false, false);
        Assert.That(CharacterMovement.ResolveFacingDirection(forward, 0), Is.EqualTo(-Vector2.UnitY));
        var east = CharacterMovement.ResolveFacingDirection(forward, MathF.PI / 2);
        Assert.That(east.X, Is.EqualTo(1).Within(.00001f));
        Assert.That(east.Y, Is.EqualTo(0).Within(.00001f));
    }
}
