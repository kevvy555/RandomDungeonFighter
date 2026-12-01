using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalPopulationPlacementTest
{
    [Test]
    public void ResolvesBodyDungeonAndExactElevationFromGeneratedMetadata()
    {
        var body = CreateBody();
        var level = PhysicalDungeonLevel.Resolve(body,VoxelAddress.FromAbsolute(-2,2,3,8),8);
        Assert.That(level!.Value.DungeonIndex,Is.EqualTo(1));
        Assert.That(PhysicalDungeonLevel.Resolve(body,VoxelAddress.FromAbsolute(-2,2,4,8),8),Is.Null);
        Assert.That(PhysicalDungeonLevel.Resolve(body,VoxelAddress.FromAbsolute(0,2,3,8),8),Is.Null);
    }

    [Test]
    public void PlacementUsesSupportedCellsAndDoesNotOverlapReservedActor()
    {
        var body = CreateBody();
        var world = new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body));
        var level = body.DungeonLayout!.Levels.Single(l=>l.DungeonIndex==1);
        var placement = new PhysicalPopulationPlacement(body,world,level,
            VoxelAddress.FromAbsolute(5,5,3,8).Center);
        MonsterInstance Actor() => new()
        {
            Position = new SpatialCoordinate(0,0,0,-2,2,0), DungeonIndex=1,
            OriginRoomCenterX=-2,OriginRoomCenterY=2,OriginRoomRadius=2,CollisionRadius=.25f
        };
        var first=Actor(); var second=Actor();
        Assert.That(placement.TryPlace(first),Is.True);
        Assert.That(placement.TryPlace(second),Is.True);
        Assert.That(second.Position,Is.Not.EqualTo(first.Position));
        Assert.That(first.UsesPhysicalPosition,Is.True);
        Assert.That(first.Position.Local.Z,Is.EqualTo(3.2501f).Within(.0002));
    }

    [Test]
    public void AnatomicalSpawnUsesRealRigHeightAndReservesThePlayersFullEnvelope()
    {
        var body=CreateBody();
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body));
        var level=body.DungeonLayout!.Levels.Single(l=>l.DungeonIndex==1);
        MonsterInstance Actor()
        {
            var actor=new MonsterInstance{Position=new SpatialCoordinate(0,0,0,-2,2,0),
                DungeonIndex=1,OriginRoomCenterX=-2,OriginRoomCenterY=2,OriginRoomRadius=2,CollisionRadius=.15f};
            actor.SetBodyParts(new SpeciesBodyGenerator().Generate(InitialSpeciesData.Human.Definition,42));
            return actor;
        }
        PhysicalClearanceShape Shape(MonsterInstance actor)=>new(
            AnatomicalCollisionEnvelope.FromStandingRig(CreatureRigLayout.Build(actor.BodyParts)),Vector3.UnitZ);
        var first=Actor();var shape=Shape(first);
        var center=VoxelAddress.FromAbsolute(-2,2,3,8).Center;
        var player=SpatialCoordinateMath.Translate(center,8,0,0,shape.HalfHeight-.5+.5);
        var placement=new PhysicalPopulationPlacement(body,world,level,player,Shape,shape);
        Assert.That(shape.HalfHeight,Is.GreaterThan(.25f));
        Assert.That(placement.TryPlace(first),Is.True);
        Assert.That(VoxelAddress.FromPosition(first.Position,8),Is.Not.EqualTo(VoxelAddress.FromPosition(center,8)));
        Assert.That(first.Position.Local.Z,Is.EqualTo(3+shape.HalfHeight+.0001f).Within(.0002));
        Assert.That(shape.Overlaps(PhysicalSight.Difference(first.Position,player,8),shape),Is.False);
        var second=Actor();
        Assert.That(placement.TryPlace(second),Is.True);
        Assert.That(shape.Overlaps(PhysicalSight.Difference(first.Position,second.Position,8),Shape(second)),Is.False);
    }

    private static CelestialBodyState CreateBody()
    {
        var body=new CelestialBodyState { DungeonLayout=new SphereDungeonLayout() };
        body.DungeonLayout.Levels.Add(new(0,3,3d/8,10,1));
        body.DungeonLayout.Levels.Add(new(0,3,3d/8,10,2));
        body.RegisterStructure(7,new StructureDisplayInfo("Room",new[] { ("Dungeon Index","1"),("Level Index","0") }));
        for(var x=-3;x<=-1;x++)
        {
            body.SetRoom(x,2,3);
            body.SetStructureId(x,2,3,7);
        }
        return body;
    }
}
