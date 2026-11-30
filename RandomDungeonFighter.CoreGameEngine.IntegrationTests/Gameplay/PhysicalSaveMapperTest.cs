using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalSaveMapperTest
{
    private static PhysicalSaveDocument Fixture()
    {
        var player=new Character{StaminaCurrent=31,Essence=7};
        var config=new SessionConfig(64,42,6,RoomCount:4,MinLevelCount:1,MaxLevelCount:1,
            MinDungeonWidth:1,MaxDungeonWidth:1,MinDungeonLength:1,MaxDungeonLength:1,
            MinDungeonHeight:1,MaxDungeonHeight:1,MaxDungeonSegments:1);
        var session=GameSession.CreateOnCelestialBody(player.Id,config,1,1);
        var first=session.SphereDigStates.First();
        var p=session.World.Player.Position;
        session.LastControllerSnapshot=new ControllerSnapshot
        {Physical=new PhysicalMovementSnapshot(p,PhysicalMovementContext.Underground,first.Key,0,0,0,1,0)};
        var part=new ItemPartComponent(EntityId.New(),new("part"),new("mat_iron"),50,50,
            Transform3D.Identity,new DurabilityState(.7),new InstabilityState(2),.1,.2,.1);
        var item=new ItemInstance(new SchemaVersion(1),new DefinitionVersion("1.0"),EntityId.New(),part.PartId)
            {OwnerCharacterId=player.Id,LifecycleState=ItemLifecycleState.Finalized};
        item.Parts.Add(part.PartId,part);
        var hand=new BodyPartComponent(EntityId.New(),new("hand"),BodyPartType.Hand,.1,.1,.1);
        player.SetBodyParts(new[]{hand});player.AddOwnedItem(item.ItemId);hand.HeldItemId=item.ItemId;
        var monster=new MonsterInstance{Id=EntityId.New(),SpeciesId="orc"};
        monster.SetPhysicalLocation(p,0,0,64);first.Value.Monsters.Add(monster);
        first.Value.SetDug(-123,45,67);
        session.SavedPhysicalRuntime=new PhysicalRuntimeSave
        {
            PlayerCooldown=.4f,CombatRandomState=123,RewardRandomState=456,
            ScrapCleanupDays=new(){{first.Key,0}},
            Swings=new(){new PhysicalSwingSave{AttackerId=player.Id.Value,BodyId=first.Key,WeaponId=item.ItemId.Value,
                ActionId=Guid.NewGuid(),X=1,Duration=1,ImpactFraction=.5f,Elapsed=.7f,ImpactConsumed=true,
                GripStyle=(int)RandomDungeonFighter.CoreGameEngine.Animation.GripStyle.OneHandLight,
                Hands=new(){hand.ComponentId.Value}}},
            Ai=new PhysicalAiSave{BodyId=first.Key,RandomState=789,Accumulator=.03f,
                Brains=new(){new PhysicalBrainSave{ActorId=monster.Id.Value,LastKnown=p,
                    Path=new[]{VoxelAddress.FromPosition(p,64)},Next=1,Repath=.2f,Wander=-.1f}}}
        };
        return PhysicalSaveMapper.Capture(session,player,new[]{item},4321);
    }

    [Test]
    public void CompleteGenerationRetainsWorldEditsGripAndRuntimeThroughJson()
    {
        var doc=Fixture();
        var restored=PhysicalSaveMapper.Restore(JsonSerializer.Deserialize<PhysicalSaveDocument>(JsonSerializer.Serialize(doc))!);
        var bodyId=doc.Session.PhysicalMovement!.BodyId!.Value;
        Assert.That(restored.Session.SphereDigStates[bodyId].IsDug(-123,45,67),Is.True);
        Assert.That(restored.Session.SphereDigStates.Keys,Is.EquivalentTo(doc.World.CelestialBodyStates.Keys.Select(Guid.Parse)));
        Assert.That(restored.Character.StaminaCurrent,Is.EqualTo(31));
        Assert.That(restored.Character.Essence,Is.EqualTo(7));
        Assert.That(restored.Character.MainHandItemId,Is.EqualTo(restored.Items.Single().ItemId));
        Assert.That(restored.Items.Single().Parts.Values.Single().Durability.Current01,Is.EqualTo(.7));
        Assert.That(restored.Session.SavedPhysicalRuntime!.Swings.Single().ImpactConsumed,Is.True);
        Assert.That(restored.Session.SavedPhysicalRuntime.Ai!.Brains.Single().Path,Is.EqualTo(doc.Session.Runtime!.Ai!.Brains.Single().Path));
        Assert.That(restored.Session.SavedPhysicalRuntime.CombatRandomState,Is.EqualTo(123UL));
        Assert.That(restored.Session.SavedPhysicalRuntime.ScrapCleanupDays[bodyId],Is.Zero);
        Assert.That(doc.Session.TotalGameSeconds,Is.EqualTo(4321));
    }

    [Test]
    public void DuplicateItemAndDuplicateAcceptedActionAreRejected()
    {
        var doc=Fixture();
        doc.Items.Items.Add(doc.Items.Items[0]);
        Assert.Throws<InvalidDataException>(()=>PhysicalSaveMapper.Restore(doc));
        doc.Items.Items.RemoveAt(1);
        doc.Session.Runtime!.Swings.Add(doc.Session.Runtime.Swings[0]);
        Assert.Throws<InvalidDataException>(()=>PhysicalSaveMapper.Restore(doc));
    }

    [Test]
    public void MissingInventoryReferenceAndInvalidAiCursorAreRejected()
    {
        var doc=Fixture();
        var item=doc.Items.Items.Single();doc.Items.Items.Clear();
        Assert.Throws<InvalidDataException>(()=>PhysicalSaveMapper.Restore(doc));
        doc.Items.Items.Add(item);
        doc.Session.Runtime!.Ai!.Brains.Single().Next=2;
        Assert.Throws<InvalidDataException>(()=>PhysicalSaveMapper.Restore(doc));
    }
    [TestCase(PhysicalMovementContext.Space)]
    [TestCase(PhysicalMovementContext.Surface)]
    public void GenerationRoundTripsOtherPhysicalContextsWithoutInventingPosition(PhysicalMovementContext context)
    {
        var doc=Fixture();doc.Session.Runtime=null;
        doc.Session.PhysicalMovement!.Context=(int)context;
        if(context==PhysicalMovementContext.Space)
        {
            doc.Session.PhysicalMovement.BodyId=null;
            doc.Session.PlayerPosition.SegX=10000;doc.Session.PlayerPosition.SegY=-9000;
            doc.Session.PhysicalMovement.VelocityX=3;
        }
        var restored=PhysicalSaveMapper.Restore(JsonSerializer.Deserialize<PhysicalSaveDocument>(JsonSerializer.Serialize(doc))!);
        var state=restored.Session.LastControllerSnapshot!.Physical!;
        Assert.That(restored.Session.IsPhysicalOnly,Is.True);
        Assert.That(restored.Session.Spatial!.TrackedSegmentCount,Is.Zero);
        Assert.That(restored.Session.Map.Width,Is.EqualTo(1));
        Assert.That(state.Context,Is.EqualTo(context));
        Assert.That(state.Position.Segment.SegX,Is.EqualTo(doc.Session.PlayerPosition.SegX));
        Assert.That(state.Position.Segment.SegY,Is.EqualTo(doc.Session.PlayerPosition.SegY));
        Assert.That(state.BodyId,Is.EqualTo(doc.Session.PhysicalMovement.BodyId));
        Assert.That(state.VelocityX,Is.EqualTo(doc.Session.PhysicalMovement.VelocityX));
    }
    [Test]
    public void HeadNodPhaseRoundTripsAndInvalidPhaseIsRejected()
    {
        var doc=Fixture();
        var runtime=doc.Session.Runtime!;
        runtime.Nod=new(doc.Session.CharacterId,doc.Session.PhysicalMovement!.BodyId!.Value,.22f);
        var restored=PhysicalSaveMapper.Restore(JsonSerializer.Deserialize<PhysicalSaveDocument>(JsonSerializer.Serialize(doc))!);
        Assert.That(restored.Session.SavedPhysicalRuntime!.Nod,Is.EqualTo(runtime.Nod));
        runtime.Nod=runtime.Nod with {Elapsed=1};
        Assert.Throws<InvalidDataException>(()=>PhysicalSaveMapper.Restore(doc));
    }

    [Test]
    public void InactiveBodyAiRoundTripsAndDuplicateBodyCheckpointIsRejected()
    {
        var doc=Fixture();
        var runtime=doc.Session.Runtime!;
        runtime.InactiveAi.Add(runtime.Ai!);runtime.Ai=null;
        var restored=PhysicalSaveMapper.Restore(JsonSerializer.Deserialize<PhysicalSaveDocument>(JsonSerializer.Serialize(doc))!);
        Assert.That(restored.Session.SavedPhysicalRuntime!.InactiveAi.Single().RandomState,Is.EqualTo(789UL));
        runtime.Ai=runtime.InactiveAi.Single();
        Assert.Throws<InvalidDataException>(()=>PhysicalSaveMapper.Restore(doc));
    }
}
