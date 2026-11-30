using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalMiningYieldPlacementTest
{
    [Test]
    public void ScatterNeverPlacesYieldThroughRockAndIsRepeatable()
    {
        const int size=8;
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(0,0,0,4);
        for(var x=-10;x<=-6;x++)body.SetDug(x,0,0);
        var origin=VoxelAddress.FromAbsolute(-8,0,0,size).Center;
        var world=new WorldVolumeQueries(size,a=>new CelestialSegmentVolume(a,size,sphere,body));
        for(var seed=0;seed<64;seed++)
        {
            var p=PhysicalMiningYieldPlacement.Find(world,body.Doors,origin,seed);
            Assert.That(p,Is.EqualTo(PhysicalMiningYieldPlacement.Find(world,body.Doors,origin,seed)));
            Assert.That(world.IsSolid(p),Is.False);
            Assert.That(PhysicalSight.IsClear(world,body.Doors,origin,p),Is.True);
            Assert.That(PhysicalSight.Difference(p,origin,size).Length(),Is.LessThanOrEqualTo(1.501f));
        }
    }

    [Test]
    public void FullyEnclosedCellKeepsYieldAccessibleAtPlayerPosition()
    {
        const int size=8;
        var body=new CelestialBodyState();body.SetDug(0,0,0);
        var sphere=new SphereRegionShape(0,0,0,4);
        var origin=VoxelAddress.FromAbsolute(0,0,0,size).Center;
        var world=new WorldVolumeQueries(size,a=>new CelestialSegmentVolume(a,size,sphere,body));
        Assert.That(PhysicalMiningYieldPlacement.Find(world,body.Doors,origin,17),Is.EqualTo(origin));
    }
}
