using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class PhysicalActorCollisionTest
{
    private static SpatialCoordinate At(float x,float y,float z) =>
        SpatialCoordinateMath.Normalize(new SpatialCoordinate(0,0,0,x,y,z),8);

    private static MonsterInstance Monster(float x,float y,float z,double strength=10)
    {
        var actor=new MonsterInstance { CollisionRadius=.35f, Strength=strength, IsActive=true };
        actor.SetPhysicalLocation(At(x,y,z),0,0,8);
        return actor;
    }

    private static PhysicalActorCollision Create(CelestialBodyState body, bool wall=false)
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            wall && a.SegX>=1 ? SegmentTileKind.Rock : SegmentTileKind.Open));
        return new PhysicalActorCollision(new TerrainMotionSolver(world),()=>body);
    }

    [Test]
    public void StrongPlayerPushesMonsterAcrossSegmentBoundaryWithoutOverlap()
    {
        var body=new CelestialBodyState();
        var monster=Monster(7.8f,2,2,5);
        body.Monsters.Add(monster);
        var collision=Create(body);
        var start=At(7,2,2);
        var result=collision.MovePlayer(start,new Vector3(1,0,0),.35f,50);
        Assert.That(monster.Position.Segment.SegX,Is.EqualTo(1));
        Assert.That(collision.IsBlocked(result,.35f),Is.False);
        Assert.That(SpatialCoordinateMath.RelativeTo(result,start,8).X,Is.GreaterThan(.5));
    }

    [Test]
    public void DifferentElevationDoesNotBlockAndUnconvertedActorIsIgnored()
    {
        var body=new CelestialBodyState();
        body.Monsters.Add(Monster(2,2,3));
        body.Monsters.Add(new MonsterInstance { Position=At(2,2,2), IsActive=true });
        var collision=Create(body);
        Assert.That(collision.IsBlocked(At(2,2,2),.35f),Is.False);
        var result=collision.MovePlayer(At(1,2,2),Vector3.UnitX,.35f,10);
        Assert.That(SpatialCoordinateMath.RelativeTo(result,At(2,2,2),8).X,Is.EqualTo(0).Within(.0001));
    }

    [Test]
    public void OneCorpseSlowsAndTwoCorpsesBlock()
    {
        var body=new CelestialBodyState();
        body.DeadMonsters.Add(Monster(2,2,2));
        var collision=Create(body);
        Assert.That(collision.CorpseSpeed(At(2,2,2),.35f),Is.EqualTo(.4f));
        Assert.That(collision.IsBlocked(At(2,2,2),.35f),Is.False);
        body.DeadMonsters.Add(Monster(2,2,2));
        Assert.That(collision.IsBlocked(At(2,2,2),.35f),Is.True);
        var result=collision.MovePlayer(At(1,2,2),Vector3.UnitX,.35f,10);
        Assert.That(collision.IsBlocked(result,.35f),Is.False);
    }

    [Test]
    public void PushCannotMoveMonsterThroughSolidWall()
    {
        var body=new CelestialBodyState();
        var monster=Monster(7.6f,2,2);
        body.Monsters.Add(monster);
        var collision=Create(body,true);
        var result=collision.MovePlayer(At(6.8f,2,2),Vector3.UnitX,.35f,100);
        Assert.That(monster.Position.Segment.SegX,Is.Zero);
        Assert.That(monster.Position.Local.X,Is.LessThanOrEqualTo(7.65f));
        Assert.That(collision.IsBlocked(result,.35f),Is.False);
    }
    [Test]
    public void MonsterPushUsesEqualSeparationRegardlessOfStrength()
    {
        var body=new CelestialBodyState();var a=Monster(2,2,2,100);var b=Monster(2.8f,2,2,1);
        body.Monsters.AddRange(new[]{a,b});
        var collision=Create(body);
        a.Position=collision.MoveMonster(a,new Vector3(.3f,0,0),At(6,6,2),.35f);
        Assert.That(a.Position.Local.X,Is.EqualTo(2.2f).Within(.001));
        Assert.That(b.Position.Local.X,Is.EqualTo(2.9f).Within(.001));
        Assert.That(collision.IsBlocked(a.Position,.35f,a),Is.False);
    }

    [Test]
    public void MonsterCannotPushAnotherMonsterIntoPlayer()
    {
        var body=new CelestialBodyState();var a=Monster(2,2,2);var b=Monster(2.8f,2,2);
        body.Monsters.AddRange(new[]{a,b});
        var collision=Create(body);
        var player=At(3.5f,2,2);var previous=b.Position;
        a.Position=collision.MoveMonster(a,Vector3.UnitX,player,.35f);
        Assert.That(b.Position,Is.EqualTo(previous));
        Assert.That(collision.IsBlocked(a.Position,.35f,a),Is.False);
    }

    [Test]
    public void CoincidentStationaryMonstersSeparateWithoutMovingPlayer()
    {
        var body=new CelestialBodyState();var a=Monster(2,2,2);var b=Monster(2,2,2);
        body.Monsters.AddRange(new[]{a,b});
        var collision=Create(body);
        a.Position=collision.RecoverMonster(a,At(6,6,2),.35f,10);
        Assert.That(collision.IsBlocked(a.Position,.35f,a),Is.False);
        Assert.That((a.Position.Local.X+b.Position.Local.X)/2,Is.EqualTo(2).Within(.0001));
    }

    [Test]
    public void StationaryPlayerOverlapRecoveryUsesLegacyStrengthShare()
    {
        var body=new CelestialBodyState();var actor=Monster(2.4f,2,2,10);
        body.Monsters.Add(actor);
        var collision=Create(body);
        var player=At(2,2,2);
        actor.Position=collision.RecoverMonster(actor,player,.35f,30);
        Assert.That(actor.Position.Local.X,Is.EqualTo(2.625f).Within(.001));
        for(var i=0;i<8;i++)actor.Position=collision.RecoverMonster(actor,player,.35f,30);
        Assert.That(collision.IsBlocked(player,.35f),Is.False);
    }

    [Test]
    public void StackOccupiesEntireCanonicalVoxelButNotOtherFloor()
    {
        var body=new CelestialBodyState();
        body.DeadMonsters.Add(Monster(2.05f,2.05f,2.05f));
        body.DeadMonsters.Add(Monster(2.05f,2.05f,2.05f));
        var collision=Create(body);
        Assert.That(collision.IsBlocked(At(2.95f,2.95f,2.5f),.15f),Is.True);
        Assert.That(collision.IsBlocked(At(2.95f,2.95f,3.5f),.15f),Is.False);
    }

    [TestCase(float.NaN,.35f)]
    [TestCase(-1f,.35f)]
    [TestCase(.9f,.49f)]
    [TestCase(.2f,.2f)]
    public void PhysicalRadiusHasSingleFiniteClearancePolicy(float value,float expected)
        =>Assert.That(PhysicalActorCollision.Radius(value),Is.EqualTo(expected));
    [Test]
    public void PlayerCanLeaveStackCreatedUnderfootButCannotEnterItAgain()
    {
        var body=new CelestialBodyState();
        body.DeadMonsters.Add(Monster(2.5f,2.5f,2.5f));
        body.DeadMonsters.Add(Monster(2.5f,2.5f,2.5f));
        var collision=Create(body);
        var start=At(2.5f,2.5f,2.5f);
        var escaped=collision.MovePlayer(start,new Vector3(2,0,0),.35f,10);
        Assert.That(collision.IsBlocked(escaped,.35f),Is.False);
        var returned=collision.MovePlayer(escaped,new Vector3(-3,0,0),.35f,10);
        Assert.That(collision.IsBlocked(returned,.35f),Is.False);
        Assert.That(returned.Local.X,Is.GreaterThanOrEqualTo(3.35f-.001f));
    }

    [Test]
    public void MonsterPushCannotRemoveGroundSupportAtOpenShaft()
    {
        var body=new CelestialBodyState();
        for(var x=1;x<=5;x++)body.SetRoom(x,2,2);
        for(var x=3;x<=5;x++)body.SetRoom(x,2,1);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body));
        var terrain=new TerrainMotionSolver(world);
        var collision=new PhysicalActorCollision(terrain,()=>body);
        var a=Monster(1.5f,2.5f,2.3501f);var b=Monster(2.5f,2.5f,2.3501f);
        body.Monsters.AddRange(new[]{a,b});
        a.Position=collision.MoveMonster(a,new Vector3(3,0,0),At(6,6,2),.35f);
        Assert.That(terrain.CanOccupy(b.Position,.35f),Is.True);
        Assert.That(terrain.CanOccupy(SpatialCoordinateMath.Translate(b.Position,8,0,0,-.025),.35f),Is.False);
        Assert.That(b.Position.Local.X,Is.LessThanOrEqualTo(3.35f));
    }

    [Test]
    public void AnatomicalPushUsesHeightAndWidthAcrossSegmentBoundary()
    {
        var body=new CelestialBodyState();
        var actor=Monster(7.85f,2,2.4f,5);body.Monsters.Add(actor);
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.16f,.45f),Vector3.UnitZ);
        var world=new WorldVolumeQueries(8,p=>new UniformSegmentVolume(p,8,SegmentTileKind.Open));
        var collision=new PhysicalActorCollision(new TerrainMotionSolver(world),()=>body,resolveShape:_=>shape);
        var end=collision.MovePlayer(At(7.4f,2,2),Vector3.UnitX*.9f,shape,50);
        Assert.That(actor.Position.Segment.SegX,Is.EqualTo(1));
        Assert.That(collision.IsBlocked(end,shape),Is.False);
        Assert.That(PhysicalSight.Difference(end,At(7.4f,2,2),8).X,Is.GreaterThan(.4f));
    }

    [Test]
    public void AnatomicalOverlapRecoveryPreservesFixedPlayerAndClearsStandingHeight()
    {
        var body=new CelestialBodyState();var actor=Monster(2.1f,2,2.6f);body.Monsters.Add(actor);
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.2f,.45f),Vector3.UnitZ);
        var world=new WorldVolumeQueries(8,p=>new UniformSegmentVolume(p,8,SegmentTileKind.Open));
        var collision=new PhysicalActorCollision(new TerrainMotionSolver(world),()=>body,resolveShape:_=>shape);
        var player=At(2,2,2);
        Assert.That(collision.IsBlocked(player,shape),Is.True);
        for(var i=0;i<12;i++)actor.Position=collision.RecoverMonster(actor,player,shape,30);
        Assert.That(collision.IsBlocked(player,shape),Is.False);
    }

    [Test]
    public void AnatomicalRelativeSweepCannotCrossAnActorBetweenEndpoints()
    {
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ);
        Assert.That(shape.SweptConflict(new(-1,0,.7f),new(1,0,.7f),shape),Is.True);
        Assert.That(shape.SweptConflict(new(-1,0,1),new(1,0,1),shape),Is.False);
        Assert.That(shape.SweptConflict(new(-1,.5f,0),new(1,.5f,0),shape),Is.False);
    }
}
