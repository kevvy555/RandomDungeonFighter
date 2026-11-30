using NUnit.Framework;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

public sealed class PhysicalEntranceConnectorTest
{
    [Test]
    public void LineCrossesAllAxesWithOnlyFaceAdjacentSteps()
    {
        var start=VoxelAddress.FromAbsolute(-9,3,7,8);
        var end=VoxelAddress.FromAbsolute(1,-1,10,8);
        var path=PhysicalEntranceConnector.FaceConnectedLine(start,end,8);
        Assert.That(path.Count,Is.EqualTo(18));
        Assert.That(path[0],Is.EqualTo(start));
        Assert.That(path[^1],Is.EqualTo(end));
        for(var i=1;i<path.Count;i++)
        {
            var d=SpatialCoordinateMath.RelativeTo(path[i].Center,path[i-1].Center,8);
            Assert.That(Math.Abs(d.X)+Math.Abs(d.Y)+Math.Abs(d.Z),Is.EqualTo(1));
        }
    }

    [Test]
    public void GeneratedEntranceConnectsToOutsideWithoutChangingExistingEntrance()
    {
        var sphere=new SphereRegionShape(0,0,0,2);
        var body=new CelestialBodyState();
        body.SetDug(10,0,0);
        body.SetDungeonEntrance(0,10,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,0,16,0,0,0);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(8,42,6),8,new Random(42));
        Assert.That(PhysicalEntranceConnector.TryConnect(sphere,8,body,allocation,0),Is.True);
        for(var x=11;x<16;x++)Assert.That(body.IsShaft(x,0,0),Is.True);
        Assert.That(body.GetDungeonEntrance(0),Is.EqualTo((10L,0L,0L)));
        Assert.That(body.IsShaft(10,0,0),Is.False);
    }

    [Test]
    public void PrecarvedSurfaceMarkerBecomesClimbableButRoomIdentityIsRetained()
    {
        var sphere=new SphereRegionShape(0,0,0,2);
        var body=new CelestialBodyState();
        body.SetRoom(10,0,0);
        body.SetRoom(11,0,0);
        body.SetDug(14,0,0);
        body.SetDungeonEntrance(0,10,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,0,14,0,0,0);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(8,42,6),8,new Random(42));
        Assert.That(PhysicalEntranceConnector.TryConnect(sphere,8,body,allocation,0),Is.True);
        Assert.That(body.IsRoom(11,0,0),Is.True);
        Assert.That(body.IsShaft(11,0,0),Is.False);
        Assert.That(body.IsShaft(14,0,0),Is.True);
        Assert.That(body.IsShaft(15,0,0),Is.True);
    }

    [Test]
    public void MissingCarvedEntranceDoesNotCreateAnUnconnectedTunnel()
    {
        var sphere=new SphereRegionShape(0,0,0,2);
        var body=new CelestialBodyState();
        body.SetDungeonEntrance(0,10,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,0,14,0,0,0);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(8,42,6),8,new Random(42));
        Assert.That(PhysicalEntranceConnector.TryConnect(sphere,8,body,allocation,0),Is.False);
        Assert.That(body.DugCount,Is.Zero);
    }
}
