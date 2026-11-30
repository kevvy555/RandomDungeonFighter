using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalWorldInteractionTest
{
    private const int Size=8;
    [Test]
    public void DropPositionCannotPassThroughRockAndFallsBackToClearOrigin()
    {
        var body=new CelestialBodyState();
        body.SetRoom(0,2,3);
        var world=new WorldVolumeQueries(Size,a=>new CelestialSegmentVolume(a,Size,new SphereRegionShape(0,0,0,10),body));
        var origin=VoxelAddress.FromAbsolute(0,2,3,Size).Center;
        Assert.That(PhysicalWorldInteraction.TryFindDropPosition(world,body,origin,Vector3.UnitX,.2,.2,.2,out var position),Is.True);
        Assert.That(position,Is.EqualTo(origin));
        var blocked=new CelestialBodyState();
        var solidWorld=new WorldVolumeQueries(Size,a=>new CelestialSegmentVolume(a,Size,new SphereRegionShape(0,0,0,10),blocked));
        Assert.That(PhysicalWorldInteraction.TryFindDropPosition(solidWorld,blocked,origin,Vector3.UnitX,.2,.2,.2,out _),Is.False);
    }
}
