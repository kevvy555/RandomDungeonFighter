using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

public sealed class PhysicalCombatDropsTest
{
    private const int Size=8;
    private static SpatialCoordinate P(int x,int y=2,int z=3)=>VoxelAddress.FromAbsolute(x,y,z,Size).Center;

    [TestCase(false)]
    [TestCase(true)]
    public void SeveredArmReleasesDescendantGripWithoutDuplicatingWorldItem(bool sharedGrip)
    {
        BodyPartComponent Part(BodyPartType type) =>
            new(EntityId.New(),new DefinitionId(type.ToString()),type,.2,.3,.2){MaterialId=new DefinitionId("mat_meat")};
        var creature=new Character();
        var torso=Part(BodyPartType.Torso);
        var upper=Part(BodyPartType.UpperArm);
        var lower=Part(BodyPartType.LowerArm);
        var hand=Part(BodyPartType.Hand);
        var otherUpper=Part(BodyPartType.UpperArm);
        var otherLower=Part(BodyPartType.LowerArm);
        var otherHand=Part(BodyPartType.Hand);
        otherUpper.SideIndex=otherLower.SideIndex=otherHand.SideIndex=1;
        creature.SetBodyParts(new[]{torso,upper,lower,hand,otherUpper,otherLower,otherHand});
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var lost=layout.Parts.Single(p=>p.Part==hand).ParentId;
        Assert.That(lost,Is.EqualTo(lower.ComponentId));
        Assert.That(layout.Parts.Single(p=>p.Part==lower).ParentId,Is.EqualTo(upper.ComponentId));
        var id=EntityId.New();
        var storage=new ItemStorageService();
        var item=new ItemInstance(default,default,id,EntityId.New()){OwnerCharacterId=creature.Id};
        storage.StoreItem(item);
        creature.AddOwnedItem(id);
        hand.HeldItemId=id;
        if(sharedGrip)otherHand.HeldItemId=id;
        upper.IsSevered=true;
        var body=new CelestialBodyState();
        var limb=new PlacedObject{ObjectId=Guid.NewGuid(),Category=PlacedObjectCategory.BodyPart};
        var report=new SeveranceReport{SeveredPart=upper,CreatedPlacedObject=limb};
        var hit=new PhysicalMeleeContact(creature,upper,P(0),0);
        PhysicalCombatDrops.PlaceSeverance(body,hit,report,Size,5,storage);
        PhysicalCombatDrops.PlaceSeverance(body,hit,report,Size,5,storage);
        Assert.That(hand.HeldItemId,Is.Null);
        Assert.That(body.PlacedObjects.Count,Is.EqualTo(1));
        Assert.That(limb.DetachedAnatomy,Is.Not.Null);
        Assert.That(limb.DetachedAnatomy!.Parts.Select(p=>p.ComponentId),Is.EquivalentTo(new[]{upper.ComponentId.Value,lower.ComponentId.Value,hand.ComponentId.Value}));
        Assert.That(body.DroppedItems.Count,Is.EqualTo(sharedGrip?0:1));
        Assert.That(creature.OwnsItem(id),Is.EqualTo(sharedGrip));
        Assert.That(item.OwnerCharacterId,Is.EqualTo(sharedGrip?(EntityId?)creature.Id:null));
        if(!sharedGrip)Assert.That(body.DroppedItems.Single().Position,Is.EqualTo(P(0)));
        else Assert.That(otherHand.HeldItemId,Is.EqualTo(id));
        var newItem=EntityId.New();
        // Occupy the remaining functional hand, whether or not it shared the original item.
        otherHand.HeldItemId=newItem;
        Assert.That(creature.TryHoldItem(EntityId.New()),Is.False);
        // A stale grip on the lost hand cannot become the main weapon again.
        hand.HeldItemId=id;
        Assert.That(creature.MainHandItemId,Is.EqualTo(newItem));
        Assert.That(layout.GetDetachedPartIds(),Does.Contain(hand.ComponentId));
        Assert.That(layout.GetDetachedPartIds(),Does.Not.Contain(otherHand.ComponentId));
    }
    [Test]
    public void ConsumedSeveranceReportCannotRespawnPickedUpLimb()
    {
        var source=new Character();
        var arm=new BodyPartComponent(EntityId.New(),new("arm"),BodyPartType.UpperArm,.2,.3,.2);
        source.SetBodyParts(new[]{arm});arm.IsSevered=true;
        var limb=new PlacedObject{ObjectId=Guid.NewGuid(),Category=PlacedObjectCategory.BodyPart};
        var report=new SeveranceReport{SeveredPart=arm,CreatedPlacedObject=limb};
        var body=new CelestialBodyState();var store=new ItemStorageService();
        var hit=new PhysicalMeleeContact(source,arm,P(-1),0);
        PhysicalCombatDrops.PlaceSeverance(body,hit,report,Size,20,store,_=>1000);
        Assert.That(limb.Mass,Is.EqualTo(12).Within(1e-5));
        var receiver=new Character();
        receiver.SetBodyParts(new[]{new BodyPartComponent(EntityId.New(),new("hand"),BodyPartType.Hand,.1,.1,.1)});
        Assert.That(new PlacedPickupService(store).TryPickupPhysicalBodyPart(limb,receiver),Is.True);
        body.PlacedObjects.Remove(limb);
        PhysicalCombatDrops.PlaceSeverance(body,hit,report,Size,21,store,_=>1000);
        Assert.That(body.PlacedObjects,Is.Empty);
        Assert.That(receiver.HeldBodyParts.Keys,Is.EquivalentTo(new[]{new EntityId(limb.ObjectId)}));
    }
    [Test]
    public void DetachedWeaponImpactCanPublishEachComponentOnlyOnceEvenAfterPickup()
    {
        var part=new ItemPartComponent(EntityId.New(),new("part"),new("mat_iron"),50,50,
            Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),.1,.2,.1,_=>1000);
        var weapon=new ItemInstance(default,default,EntityId.New(),EntityId.New());
        var wielder=new Character();var store=new ItemStorageService();var body=new CelestialBodyState();
        var result=new MiningSwingResult(true,SwingBlockReason.None,1,0,0,1,.5,false,
            new[]{part.PartId},new[]{new DetachedPartSnapshot(part.PartId,part)},wielder,weapon,
            Array.Empty<RandomDungeonFighter.CoreGameEngine.Items.Events.IGameEvent>());
        PhysicalCombatDrops.PlaceDetachedParts(body,P(0),result,store,10);
        Assert.That(body.PlacedObjects,Has.Count.EqualTo(1));
        var drop=body.PlacedObjects.Single();
        Assert.That(store.GetItem(drop.LinkedItemId)!.Parts.Keys,Is.EquivalentTo(new[]{part.PartId}));
        body.PlacedObjects.Clear();
        PhysicalCombatDrops.PlaceDetachedParts(body,P(0),result,store,11);
        Assert.That(body.PlacedObjects,Is.Empty);
    }
    [TestCase(false)]
    [TestCase(true)]
    public void DetachedContainerRetainsContentsAndTransfersOnlyValidOwnership(bool foreignOwner)
    {
        ItemPartComponent Part()=>new(EntityId.New(),new("part"),new("mat_iron"),50,50,
            Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),.1,.2,.1,_=>1000);
        var shell=Part();var inside=Part();var wielder=new Character();
        var weapon=new ItemInstance(default,default,EntityId.New(),EntityId.New()){OwnerCharacterId=wielder.Id};
        var child=new ItemInstance(default,default,EntityId.New(),inside.PartId)
            {OwnerCharacterId=foreignOwner?EntityId.New():wielder.Id};
        child.Parts.Add(inside.PartId,inside);
        if(!foreignOwner)wielder.AddOwnedItem(child.ItemId);
        shell.Compartment=new Compartment{SourcePartId=shell.PartId,MaxVolume=10,MaxWeight=10};
        shell.Compartment.Contents.Add(child.ItemId);
        var store=new ItemStorageService();store.StoreItems(new[]{weapon,child});
        var body=new CelestialBodyState();
        var result=new MiningSwingResult(true,SwingBlockReason.None,1,0,0,1,.5,false,
            new[]{shell.PartId},new[]{new DetachedPartSnapshot(shell.PartId,shell)},wielder,weapon,
            Array.Empty<RandomDungeonFighter.CoreGameEngine.Items.Events.IGameEvent>());
        var retained=PhysicalCombatDrops.PlaceDetachedParts(body,P(0),result,store,10);
        var detached=store.GetAll().Single(i=>i.Parts.ContainsKey(shell.PartId));
        Assert.That(detached.Parts[shell.PartId].Compartment!.Contents,Is.EquivalentTo(new[]{child.ItemId}));
        Assert.That(retained,Is.EqualTo(foreignOwner?1:0));
        Assert.That(body.PlacedObjects.Count,Is.EqualTo(foreignOwner?0:1));
        Assert.That(detached.OwnerCharacterId,Is.EqualTo(foreignOwner?(EntityId?)wielder.Id:null));
        Assert.That(wielder.OwnsItem(child.ItemId),Is.False);
        if(foreignOwner)Assert.That(child.OwnerCharacterId,Is.Not.Null);
        else
        {
            Assert.That(child.OwnerCharacterId,Is.Null);
            Assert.That(body.PlacedObjects.Single().Mass,Is.EqualTo(4).Within(1e-6));
        }
    }
}
