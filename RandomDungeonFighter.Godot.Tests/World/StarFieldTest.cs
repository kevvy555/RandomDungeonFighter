using NUnit.Framework;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class StarFieldTest
{
    [Test]
    public void DirectionsAreSeededAndUnitLength()
    {
        var first = StarField.Directions(123,64);
        Assert.That(StarField.Directions(123,64),Is.EqualTo(first));
        Assert.That(StarField.Directions(124,64),Is.Not.EqualTo(first));
        Assert.That(first.All(v=>Math.Abs(v.Length()-1)<.0001f),Is.True);
    }
}
