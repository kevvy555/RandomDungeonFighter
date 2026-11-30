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
    public void PhysicalChildJunctionUsesCarvedLandingEvenInsideOrdinaryBoundaryMargin()
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,4);
        var config=new SessionConfig(size,42,6,RoomCount:1,MinRoomCount:0)
            {UseConnectedPhysicalStairs=true};
        var allocation=SegmentAllocation.Compute(sphere,config,size,new Random(42));
        var state=new CelestialBodyState();
        var layout=new SphereDungeonLayout();
        Assert.That(StairGenerator.CanCarveConnectedStaircase(sphere,size,allocation,
            28,0,1,0,1,CardinalDirection.East),Is.True);
        var landing=StairGenerator.CarveStaircase(sphere,size,state,allocation,
            28,0,1,0,1,CardinalDirection.East,connectPhysicalCells:true);
        var level=new SphereDungeonLayout.LevelInfo(1,0,0,32,0);
        var child=new DungeonLevelGenerator(sphere,config,size,new Random(42),state,layout,
            allocation,level,0,0,-32,32,-1);
        child.Generate(landing.BottomX,landing.BottomY,CardinalDirection.West,isSurfaceEntrance:false);
        var junction=layout.Junctions.First(j=>j.Type==JunctionType.CorridorToStairsBottom);
        Assert.That((junction.CenterAbsX,junction.CenterAbsY),Is.EqualTo(landing));
        Assert.That(state.IsStairs(landing.BottomX,landing.BottomY,0),Is.True);
        Assert.That(state.GetDungeonEntrance(0),Is.Null);
    }

    [Test]
    public void PhysicalChildDoesNotInventLandingWhenRequestedStairCellIsMissing()
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,4);
        var config=new SessionConfig(size,42,6,RoomCount:1,MinRoomCount:0)
            {UseConnectedPhysicalStairs=true};
        var allocation=SegmentAllocation.Compute(sphere,config,size,new Random(42));
        var state=new CelestialBodyState();
        state.SetStairs(1,0,0);
        var layout=new SphereDungeonLayout();
        var child=new DungeonLevelGenerator(sphere,config,size,new Random(42),state,layout,
            allocation,new SphereDungeonLayout.LevelInfo(1,0,0,32,0),0,0,-32,32,-1);
        child.Generate(0,0,CardinalDirection.West,isSurfaceEntrance:false);
        Assert.That(layout.Junctions,Is.Empty);
        Assert.That(state.DugCount,Is.EqualTo(1));
    }

    [Test]
    public void AllocationUsesExactIntegerVoxelCoordinatesAtRemoteNegativeBoundary()
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,2);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(size,42,6),size,new Random(42));
        allocation.AllocatedSegments.Clear();
        const long tile=-9007199254740993L;
        var segment=VoxelAddress.FromAbsolute(tile,0,0,size).Segment;
        allocation.AllocatedSegments.Add(segment);
        Assert.That(allocation.IsTileInAllocatedSegment(tile,0,0,size),Is.True);
        Assert.That(allocation.IsTileInAllocatedSegment(tile+1,0,0,size),Is.False);
    }

    [Test]
    public void StairPreflightCannotBreakIntoAnEarlierDungeonOrItsSeparatingWall()
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,4);
        var config=new SessionConfig(size,42,6);
        var allocation=SegmentAllocation.Compute(sphere,config,size,new Random(42));
        var state=new CelestialBodyState();
        state.SetRoom(2,1,1);
        var reserved=new PhysicalDungeonIsolation(state);
        Assert.That(StairGenerator.CanCarveConnectedStaircase(sphere,size,allocation,
            0,0,3,0,1,CardinalDirection.East),Is.True);
        Assert.That(StairGenerator.CanCarveConnectedStaircase(sphere,size,allocation,
            0,0,3,0,1,CardinalDirection.East,reserved),Is.False);
        // Subsequent cells of the same dungeon are not part of the exclusion snapshot.
        state.SetRoom(7,7,7);
        Assert.That(reserved.IsReserved(7,7,7),Is.False);
        Assert.That(reserved.IsReserved(2,1,1),Is.True);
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
