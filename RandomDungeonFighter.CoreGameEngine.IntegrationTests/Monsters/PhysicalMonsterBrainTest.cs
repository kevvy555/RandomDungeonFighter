using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalMonsterBrainTest
{
    private static SpatialCoordinate At(int x,int y,int z=2)=>VoxelAddress.FromAbsolute(x,y,z,8).Center;
    private static MonsterInstance Actor(AiBehavior behavior=AiBehavior.Idle)
    {
        var m=new MonsterInstance{IsActive=true,Tier=SimulationTier.Full,Behavior=behavior,
            StaminaMax=100,StaminaCurrent=100,VisionRange=20,VisionArcDegrees=90,
            FacingAngle=MathF.PI/2,AttackRange=1.5f,CollisionRadius=.35f,
            OriginRoomCenterX=2,OriginRoomCenterY=2,OriginRoomRadius=2};
        m.SetPhysicalLocation(At(2,2),0,0,8);
        return m;
    }

    private static (CelestialBodyState Body,PhysicalMonsterNavigation Nav) Fixture()
    {
        var body=new CelestialBodyState();
        for(var x=-2;x<=10;x++)
        for(var y=0;y<=5;y++)body.SetRoom(x,y,2);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body));
        return(body,new PhysicalMonsterNavigation(world,body));
    }

    [Test]
    public void IdleChasesBeforeEnteringAttackAndAttackStopsMovement()
    {
        var (_,nav)=Fixture();var m=Actor();var brain=new PhysicalMonsterBrain();var rng=new Random(1);
        brain.Decide(m,nav,At(3,2),.1f,rng);
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Chase));
        Assert.That(m.EverActivated,Is.True);
        brain.Decide(m,nav,At(3,2),.1f,rng);
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Attack));
        var before=m.Position;
        brain.Move(m,nav,At(3,2),.35f,.2f);
        Assert.That(m.Position,Is.EqualTo(before));
        Assert.That(brain.Capture(m.Id.Value).Path,Is.Null);
    }

    [Test]
    public void SearchKeepsRecoveringUntilThresholdThenChases()
    {
        var (_,nav)=Fixture();var m=Actor(AiBehavior.Search);var brain=new PhysicalMonsterBrain();
        m.StaminaCurrent=74;m.StateTimer=10;
        brain.Decide(m,nav,At(4,2),.1f,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Search));
        Assert.That(brain.LastKnown,Is.EqualTo(At(4,2)));
        m.StaminaCurrent=75;
        brain.Decide(m,nav,At(4,2),.1f,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Chase));
    }

    [Test]
    public void RecoveryHitInterruptsEvenBelowLowStaminaThreshold()
    {
        var (_,nav)=Fixture();var m=Actor(AiBehavior.CombatRecovery);var brain=new PhysicalMonsterBrain();
        m.StaminaCurrent=5;m.WasRecentlyHit=true;
        brain.Decide(m,nav,At(4,2),.1f,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Chase));
        Assert.That(m.WasRecentlyHit,Is.False);
        brain.Decide(m,nav,At(4,2),.1f,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.CombatRecovery));
    }

    [TestCase(false,AiBehavior.Return)]
    [TestCase(true,AiBehavior.Wander)]
    public void InvestigationDoesNotCreateSearchRouteAndTimesOut(bool corridor,AiBehavior expected)
    {
        var (_,nav)=Fixture();var m=Actor(AiBehavior.Investigate);
        m.IsCorridorSpawn=corridor;m.StateTimer=1;
        m.OriginRoomCenterX=8;
        var brain=PhysicalMonsterBrain.Restore(new PhysicalBrainSave{LastKnown=At(0,2)});
        brain.Decide(m,nav,At(0,2),.2f,new Random(1));
        Assert.That(brain.Capture(m.Id.Value).Path,Is.Null);
        brain.Decide(m,nav,At(0,2),1,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(expected));
    }

    [Test]
    public void LostTargetChasesThenSearchesThenReturns()
    {
        var (_,nav)=Fixture();var m=Actor(AiBehavior.Attack);
        m.OriginRoomCenterX=8;
        var brain=PhysicalMonsterBrain.Restore(new PhysicalBrainSave{LastKnown=At(4,2)});
        brain.Decide(m,nav,At(0,2),.1f,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Chase));
        brain.Decide(m,nav,At(0,2),11,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Search));
        brain.Decide(m,nav,At(0,2),21,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Return));
    }

    [Test]
    public void DormantActorDoesNotUpdateTimersOrDecisions()
    {
        var (_,nav)=Fixture();var m=Actor();m.Tier=SimulationTier.Dormant;
        m.AttackCooldownRemaining=2;m.StaminaCurrent=10;
        var brain=new PhysicalMonsterBrain();
        brain.Decide(m,nav,At(3,2),10,new Random(1));
        brain.Move(m,nav,At(3,2),.35f,10);
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Idle));
        Assert.That(m.AttackCooldownRemaining,Is.EqualTo(2));
        Assert.That(m.StaminaCurrent,Is.EqualTo(10));
    }

    [Test]
    public void SavedBlockedPathCursorAndRememberedTargetRemainIndependent()
    {
        var m=Actor();var saved=new PhysicalBrainSave{ActorId=m.Id.Value,LastKnown=At(4,2),
            Path=new[]{VoxelAddress.FromPosition(At(2,2),8),VoxelAddress.FromPosition(At(3,2),8)},
            Next=1,Repath=.25f,Wander=1,BlockedTime=.5f};
        var brain=PhysicalMonsterBrain.Restore(saved);
        var copy=brain.Capture(m.Id.Value);
        saved.Path[1]=VoxelAddress.FromPosition(At(9,2),8);
        Assert.That(copy.Path![1],Is.EqualTo(VoxelAddress.FromPosition(At(3,2),8)));
        Assert.That(copy.Next,Is.EqualTo(1));
        Assert.That(copy.BlockedTime,Is.EqualTo(.5f));
        Assert.That(copy.LastKnown,Is.EqualTo(At(4,2)));
    }
    [Test]
    public void DelayedWanderActuallyChoosesReachableCorridorStep()
    {
        var (_,nav)=Fixture();var m=Actor(AiBehavior.Wander);m.IsCorridorSpawn=true;
        var brain=PhysicalMonsterBrain.Restore(new PhysicalBrainSave{Wander=.5f});
        brain.Decide(m,nav,At(0,2),.1f,new Random(1));
        Assert.That(m.Behavior,Is.EqualTo(AiBehavior.Wander));
        Assert.That(brain.Capture(m.Id.Value).Path,Is.Null);
        brain.Decide(m,nav,At(0,2),.5f,new Random(1));
        Assert.That(brain.Capture(m.Id.Value).Path,Has.Length.EqualTo(2));
    }

    [Test]
    public void BlockedRouteIsDiscardedAfterExistingRecoveryWindow()
    {
        var (body,nav)=Fixture();var m=Actor(AiBehavior.Chase);
        body.SetStairs(3,2,2);
        var brain=PhysicalMonsterBrain.Restore(new PhysicalBrainSave{LastKnown=At(4,2),
            Path=new[]{nav.Cell(m.Position),nav.Cell(At(3,2))},Next=1,Repath=1});
        var start=m.Position;
        for(var i=0;i<16;i++)brain.Move(m,nav,At(4,2),.35f,.1f);
        Assert.That(m.Position,Is.EqualTo(start));
        Assert.That(brain.Capture(m.Id.Value).Path,Is.Null);
        Assert.That(brain.Capture(m.Id.Value).Repath,Is.Zero);
    }
}
