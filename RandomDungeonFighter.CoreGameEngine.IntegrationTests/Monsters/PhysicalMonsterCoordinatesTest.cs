using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalMonsterCoordinatesTest
{
    [Test]
    public void ConvertsAbsoluteSpawnCoordinatesAndKeepsLogicalLevelSeparate()
    {
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(0,0,0,10);
        body.SetDug(-9,3,17);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,sphere,body));
        var layout=new SphereDungeonLayout();
        layout.Levels.Add(new(2,17,17d/8,10,4));
        layout.Levels.Add(new(2,-17,-17d/8,10,5));
        var monster=new MonsterInstance
        {
            Position=new SpatialCoordinate(0,0,0,-8.5f,3.5f,2),
            DungeonIndex=4,CollisionRadius=.25f
        };
        Assert.That(PhysicalMonsterCoordinates.TryConvert(monster,layout,world),Is.True);
        Assert.That(monster.Position,Is.EqualTo(VoxelAddress.FromAbsolute(-9,3,17,8).Center));
        Assert.That(monster.DepthLevel,Is.EqualTo(2));
        monster.DepthLevel=3;
        Assert.That(monster.Position,Is.EqualTo(VoxelAddress.FromAbsolute(-9,3,17,8).Center));
        Assert.That(PhysicalMonsterCoordinates.TryConvert(monster,layout,world),Is.True);
    }

    [Test]
    public void MissingLevelDoesNotMutateLegacyPosition()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Open));
        var monster=new MonsterInstance { Position=new SpatialCoordinate(0,0,0,2,3,4),DungeonIndex=5 };
        var original=monster.Position;
        Assert.That(PhysicalMonsterCoordinates.TryConvert(monster,new SphereDungeonLayout(),world),Is.False);
        Assert.That(monster.Position,Is.EqualTo(original));
        Assert.That(monster.UsesPhysicalPosition,Is.False);
    }
}
