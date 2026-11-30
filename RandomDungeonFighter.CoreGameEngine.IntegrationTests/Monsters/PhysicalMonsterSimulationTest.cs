using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalMonsterSimulationTest
{
    [TestCase(50,SimulationTier.Full)]
    [TestCase(51,SimulationTier.Reduced)]
    [TestCase(80,SimulationTier.Reduced)]
    [TestCase(81,SimulationTier.Dormant)]
    public void OriginalTierThresholdsAndActivationAreRetained(int distance,SimulationTier expected)
    {
        var m=new MonsterInstance{IsActive=true};
        m.SetPhysicalLocation(VoxelAddress.FromAbsolute(0,0,2,8).Center,1,3,8);
        var player=VoxelAddress.FromAbsolute(distance,0,2,8).Center;
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,3,1),Is.EqualTo(expected));
        m.EverActivated=true;
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,3,1),Is.EqualTo(SimulationTier.Full));
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,4,1),Is.EqualTo(SimulationTier.Dormant));
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,3,0),Is.EqualTo(SimulationTier.Dormant));
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,VoxelAddress.FromAbsolute(distance,0,3,8).Center,8,null,null),Is.EqualTo(SimulationTier.Dormant));
        m.IsActive=false;
        Assert.That(PhysicalMonsterSimulation.ResolveTier(m,player,8,3,1),Is.EqualTo(SimulationTier.Dormant));
    }
    [Test]
    public void LeavingBodyAndReturningPreservesBrainAndRandomState()
    {
        var config=new SessionConfig(64,42,6,RoomCount:4,MinLevelCount:1,MaxLevelCount:1,
            MinDungeonWidth:1,MaxDungeonWidth:1,MinDungeonLength:1,MaxDungeonLength:1,
            MinDungeonHeight:1,MaxDungeonHeight:1,MaxDungeonSegments:1);
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),config,1,1);
        var body=session.SphereDigStates.First();
        var actor=new MonsterInstance{IsActive=true};
        actor.SetPhysicalLocation(session.World.Player.Position,0,0,64);
        body.Value.Monsters.Add(actor);
        var state=new PhysicalAiSave{BodyId=body.Key,RandomState=12345,Accumulator=.04f,
            Brains=new(){new PhysicalBrainSave{ActorId=actor.Id.Value,LastKnown=actor.Position,Repath=.2f}}};
        var sim=new PhysicalMonsterSimulation();
        sim.Restore(state,session);
        sim.SelectBody(session,null);
        Assert.That(sim.Capture(session),Is.Null);
        var inactive=sim.CaptureInactive(session);
        Assert.That(inactive.Single().RandomState,Is.EqualTo(12345UL));
        var resumed=new PhysicalMonsterSimulation();
        resumed.RestoreInactive(inactive);
        resumed.SelectBody(session,body.Value);
        var restored=resumed.Capture(session)!;
        Assert.That(restored.RandomState,Is.EqualTo(12345UL));
        Assert.That(restored.Accumulator,Is.EqualTo(.04f));
        Assert.That(restored.Brains.Single().LastKnown,Is.EqualTo(actor.Position));
        Assert.That(resumed.CaptureInactive(session),Is.Empty);
    }
}
