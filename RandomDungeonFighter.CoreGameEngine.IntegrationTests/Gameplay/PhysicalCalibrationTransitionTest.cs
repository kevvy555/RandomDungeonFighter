using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalCalibrationTransitionTest
{
    private const int Size=16;
    private static (GameSession Session,CelestialBodyState Body,PhysicalMovementSnapshot Saved,WorldVolumeQueries World) Setup()
    {
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),
            new SessionConfig(Size,42,6,RoomCount:1,MinRoomCount:0,MaxDungeonLevels:1)
            {UseConnectedPhysicalStairs=true},3,3);
        var (region,sphere)=session.Spatial!.FindAllSphereRegions().First();
        var center=SpatialCoordinateMath.FromSegmentUnits(sphere.CenterX,sphere.CenterY,sphere.CenterZ,Size);
        var (x,y,z)=VoxelAddress.FromPosition(center,Size).ToAbsolute(Size);
        var body=new CelestialBodyState();
        body.SetRoom(x,y,z);body.SetRoom(x,y,z+1);
        session.SphereDigStates[region.Id]=body;
        var cell=VoxelAddress.FromAbsolute(x,y,z,Size);
        var radius=PhysicalActorCollision.Radius(session.World.Player.CollisionRadius);
        var p=SpatialCoordinateMath.Translate(cell.Center,Size,0,0,radius-.5+.0001);
        return(session,body,new PhysicalMovementSnapshot(p,PhysicalMovementContext.Underground,region.Id,0,0,0,0,0),
            new WorldVolumeQueries(Size,session.CreateVolume));
    }

    [Test]
    public void EmptyLegacyStartAlignsOnceAndMatchingSavedCalibrationDoesNotMoveAgain()
    {
        var (session,_,saved,world)=Setup();
        var calibration=new PhysicalAnatomyCalibration(3);
        var envelope=new AnatomicalCollisionEnvelope(.15f,.45f);
        var aligned=PhysicalCalibrationTransition.Prepare(session,world,saved,calibration,envelope)!;
        var cell=VoxelAddress.FromPosition(saved.Position,Size);
        Assert.That(PhysicalSight.Difference(aligned.Position,cell.Center,Size).Z,Is.EqualTo(-.0499f).Within(.0001));
        Assert.That(aligned.MetresPerTile,Is.EqualTo(3));
        Assert.That(PhysicalCalibrationTransition.Prepare(session,world,aligned,calibration,envelope),Is.EqualTo(aligned));
        Assert.That(saved.MetresPerTile,Is.Null);
    }

    [Test]
    public void PopulatedLegacyWorldRejectedWithoutMovingAnyActors()
    {
        var (session,body,saved,world)=Setup();
        var monster=new MonsterInstance();
        monster.SetPhysicalLocation(saved.Position,0,0,Size);
        body.Monsters.Add(monster);
        Assert.Throws<InvalidOperationException>(()=>PhysicalCalibrationTransition.Prepare(session,world,saved,
            new PhysicalAnatomyCalibration(3),new AnatomicalCollisionEnvelope(.15f,.45f)));
        Assert.That(monster.Position,Is.EqualTo(saved.Position));
        Assert.That(saved.MetresPerTile,Is.Null);
    }
}
