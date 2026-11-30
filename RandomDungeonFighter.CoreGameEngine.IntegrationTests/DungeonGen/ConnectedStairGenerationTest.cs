using NUnit.Framework;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

public sealed class ConnectedStairGenerationTest
{
    [TestCase(false)]
    [TestCase(true)]
    public void PhysicalOptionConnectsEachSingleWidthTreadWithoutChangingLegacyDefault(bool connected)
    {
        var sphere = new SphereRegionShape(0, 0, 0, 4);
        const int size = 8;
        var config = new SessionConfig(size, 42, 6);
        var allocation = SegmentAllocation.Compute(sphere, config, size, new Random(42));
        var state = new CelestialBodyState();
        StairGenerator.CarveStaircase(sphere, size, state, allocation,
            0, 0, 3, 0, 1, CardinalDirection.East, connectPhysicalCells: connected);
        for (var step = 1; step <= 3; step++)
        {
            Assert.That(state.IsStairs(step, 0, 3-step), Is.True);
            Assert.That(state.IsStairs(step, 0, 4-step), Is.EqualTo(connected));
        }
    }

    [Test]
    public void PhysicalGenerationFlagSurvivesConfigSerialization()
    {
        var config = new SessionConfig(8, 42, 6) { UseConnectedPhysicalStairs = true };
        Assert.That(SessionConfigSerializer.FromJson(SessionConfigSerializer.ToJson(config))!
            .UseConnectedPhysicalStairs, Is.True);
    }

    [TestCase(CardinalDirection.North)]
    [TestCase(CardinalDirection.East)]
    [TestCase(CardinalDirection.South)]
    [TestCase(CardinalDirection.West)]
    public void PhysicalPreflightAcceptsFullyContainedStairsInEveryDirection(CardinalDirection direction)
    {
        var sphere=new SphereRegionShape(0,0,0,4);
        const int size=8;
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(size,42,6),size,new Random(42));
        Assert.That(StairGenerator.CanCarveConnectedStaircase(sphere,size,allocation,
            0,0,3,0,3,direction),Is.True);
    }

    [Test]
    public void PhysicalPreflightRejectsAnUnallocatedBridgeOrLanding()
    {
        var sphere=new SphereRegionShape(0,0,0,4);
        const int size=8;
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(size,42,6),size,new Random(42));
        Assert.That(StairGenerator.CanCarveConnectedStaircase(sphere,size,allocation,
            6,0,3,0,1,CardinalDirection.East),Is.True);
        allocation.AllocatedSegments.Remove(new SegmentAddress(1,0,0));
        Assert.That(StairGenerator.CanCarveConnectedStaircase(sphere,size,allocation,
            6,0,3,0,1,CardinalDirection.East),Is.False);
    }

    [Test]
    public void PhysicalPreflightRejectsStairsThatLeaveTheSphere()
    {
        var sphere=new SphereRegionShape(0,0,0,4);
        const int size=8;
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(size,42,6),size,new Random(42));
        Assert.That(StairGenerator.CanCarveConnectedStaircase(sphere,size,allocation,
            30,0,3,0,1,CardinalDirection.East),Is.False);
    }
}
