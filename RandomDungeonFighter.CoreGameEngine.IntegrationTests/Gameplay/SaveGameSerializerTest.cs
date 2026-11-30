using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class SaveGameSerializerTest
{
    [Test]
    public void SplitSaveRestoresCorpseAndMonsterHeldLimbWithOriginalIdentity()
    {
        var config=new SessionConfig(64,42,6,RoomCount:4,MinLevelCount:1,MaxLevelCount:1,
            MinDungeonWidth:1,MaxDungeonWidth:1,MinDungeonLength:1,MaxDungeonLength:1,
            MinDungeonHeight:1,MaxDungeonHeight:1,MaxDungeonSegments:1);
        // A physical save needs a registered celestial region and canonical movement snapshot.
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),config,1,1);
        var entry=session.SphereDigStates.First();var bodyId=entry.Key;var body=entry.Value;
        session.LastControllerSnapshot=new ControllerSnapshot
        {
            Physical=new PhysicalMovementSnapshot(session.World.Player.Position,PhysicalMovementContext.Underground,bodyId,0,0,0,0,0)
        };
        var position=VoxelAddress.FromAbsolute(-65,2,3,64).Center;
        var actor=new MonsterInstance{Id=EntityId.New(),SpeciesId="orc"};
        actor.SetPhysicalLocation(position,0,0,64);
        var hand=new BodyPartComponent(EntityId.New(),new("hand"),BodyPartType.Hand,.1,.1,.1);
        actor.SetBodyParts(new[]{hand});
        var limb=new HeldBodyPart{ObjectId=EntityId.New(),PartType=BodyPartType.Hand,SpeciesId="orc",
            PrimaryMaterialId=new("mat_meat"),Width=.1,Height=.2,Depth=.1,DetachedMass=2,GameSecondsCreated=5};
        Assert.That(actor.TryHoldBodyPart(limb),Is.True);
        body.Monsters.Add(actor);
        var corpse=new MonsterInstance{Id=EntityId.New(),IsDead=true,IsActive=true,State=MonsterState.Dead,
            DeathState=new DeathState{IsDead=true,DeathGameTime=10,Stage=DecayStage.Rotten,
                FacingAngleAtDeath=1.2f,HitCount=3,CorpseIntegrity=25}};
        corpse.SetPhysicalLocation(position,0,0,64);body.DeadMonsters.Add(corpse);
        var placed=new PlacedObject{ObjectId=Guid.NewGuid(),Category=PlacedObjectCategory.BodyPart,
            PhysicalPosition=position,PhysicalWidth=.1,PhysicalHeight=.2,PhysicalDepth=.1,Mass=2};
        body.PlacedObjects.Add(placed);
        var restored=SaveGameSerializer.FromDocuments(SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));
        var state=restored.SphereDigStates[bodyId];
        var live=state.Monsters.Single();
        Assert.That(live.Id,Is.EqualTo(actor.Id));
        Assert.That(live.Position,Is.EqualTo(position));
        Assert.That(live.HeldBodyParts.Keys,Is.EquivalentTo(new[]{limb.ObjectId}));
        Assert.That(live.OwnedItemIds,Is.EquivalentTo(new[]{limb.ObjectId}));
        Assert.That(live.HeldBodyParts[limb.ObjectId].Mass,Is.EqualTo(2));
        Assert.That(live.BodyParts.Single().HeldItemId,Is.EqualTo(limb.ObjectId));
        var dead=state.DeadMonsters.Single();
        Assert.That(dead.Id,Is.EqualTo(corpse.Id));
        Assert.That(dead.Position,Is.EqualTo(position));
        Assert.That(dead.DeathState!.DeathGameTime,Is.EqualTo(10));
        Assert.That(dead.DeathState.Stage,Is.EqualTo(DecayStage.Rotten));
        Assert.That(dead.DeathState.HitCount,Is.EqualTo(3));
        Assert.That(dead.DeathState.CorpseIntegrity,Is.EqualTo(25));
        Assert.That(state.PlacedObjects.Single().ObjectId,Is.EqualTo(placed.ObjectId));
    }
}
