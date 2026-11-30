using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldObjects;

public sealed class ResourceChunkEntityTest
{
    [Test]
    public void PhysicalDimensionsRetainDoublePrecisionAndShareWorldEntityBacking()
    {
        const double width = 0.123456789012345;
        var chunk = new ResourceChunkEntity(new DefinitionId("mat_iron"), width, .2, .3, 1, 1, _ => 1000);
        PhysicalBase physical = chunk;
        WorldEntity world = chunk;
        IHoldable held = chunk;
        Assert.That(physical.Width, Is.EqualTo(width));
        Assert.That(held.Width, Is.EqualTo(width));
        Assert.That(world.Width, Is.EqualTo((float)width));
        Assert.That(chunk.Mass, Is.EqualTo(width * .2 * .3 * 1000).Within(1e-12));

        chunk.Height = .23456789012345;
        Assert.That(physical.Height, Is.EqualTo(chunk.Height));
        world.Depth = .5f;
        Assert.That(chunk.Depth, Is.EqualTo(.5));
    }
}
