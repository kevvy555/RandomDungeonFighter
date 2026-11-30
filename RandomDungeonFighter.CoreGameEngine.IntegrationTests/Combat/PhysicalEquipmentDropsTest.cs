using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

public sealed class PhysicalEquipmentDropsTest
{
    private const int Size=8;
    private static BodyPartComponent Body(BodyPartType type) =>
        new(EntityId.New(),new DefinitionId(type.ToString()),type,.2,.3,.2);
    private static ItemPartComponent Part() =>
        new(EntityId.New(),new("armour"),new("mat_iron"),50,50,Transform3D.Identity,
            new DurabilityState(1),new InstabilityState(0),.1,.2,.1,_=>1000);
    private static ItemInstance Item(Character owner,ItemPartComponent part) =>
        new(new SchemaVersion(1),new DefinitionVersion("1.0"),EntityId.New(),part.PartId)
        {OwnerCharacterId=owner.Id,IsWearable=true};
    private static void Wear(Character owner,BodyPartComponent body,ItemInstance item,ItemPartComponent part,bool armour)
    {
        item.Parts.Add(part.PartId,part);
        owner.AddOwnedItem(item.ItemId);
        body.WornItems.Add(new WornItemEntry{ItemId=item.ItemId,ItemPartId=part.PartId,MaterialCategory=armour?"Metal":"Ring"});
        if(armour)
        {
            item.ArmourCoverage??=new();
            item.ArmourCoverage.Add(new ArmourPartCoverage{ItemPartId=part.PartId,BodyPartId=body.ComponentId,
                CoveragePercent=1,ThicknessAtPart=.02f,Durability=1,MaxDurability=1});
        }
    }

    [Test]
    public void BrokenArmourPartProducesHalfMassScrapOnceAndRetainsOtherComponents()
    {
        var creature=new Character{Id=EntityId.New()};
        var arm=Body(BodyPartType.UpperArm);
        var torso=Body(BodyPartType.Torso);
        creature.SetBodyParts(new[]{torso,arm});
        var first=Part();var second=Part();
        var item=Item(creature,first);
        Wear(creature,arm,item,first,true);Wear(creature,torso,item,second,true);
        var store=new ItemStorageService();store.StoreItem(item);
        var world=new CelestialBodyState();
        var hit=new PhysicalMeleeContact(creature,arm,VoxelAddress.FromAbsolute(-1,2,3,Size).Center,0);
        var breaks=new[]{new ArmourBreakEntry{BrokenPartId=first.PartId}};
        for(var i=0;i<2;i++)
            PhysicalEquipmentDrops.ApplyArmourDamage(world,hit,new[]{item.ItemId},breaks,Size,42,store,_=>1000);
        Assert.That(world.PlacedObjects,Has.Count.EqualTo(1));
        var scrap=world.PlacedObjects.Single();
        Assert.That(scrap.Mass,Is.EqualTo(first.Mass*.5).Within(1e-6));
        Assert.That(scrap.MaterialId,Is.EqualTo(first.MaterialId));
        Assert.That(scrap.PhysicalPosition,Is.EqualTo(hit.Position));
        Assert.That(scrap.IsScrap,Is.True);
        Assert.That(first.Durability.Current01,Is.Zero);
        Assert.That(second.Durability.Current01,Is.EqualTo(1));
        Assert.That(item.Parts.Keys,Is.EquivalentTo(new[]{second.PartId}));
        Assert.That(item.RootPartId,Is.EqualTo(second.PartId));
        Assert.That(arm.WornItems,Is.Empty);
        Assert.That(torso.WornItems,Has.Count.EqualTo(1));
        Assert.That(item.PhysicalLifecycleState,Is.EqualTo(LifecycleState.Damaged));
        Assert.That(creature.OwnsItem(item.ItemId),Is.True);
    }

    [Test]
    public void PartialCoverageDamageUpdatesPhysicalConditionWithoutScrap()
    {
        var owner=new Character();var torso=Body(BodyPartType.Torso);owner.SetBodyParts(new[]{torso});
        var part=Part();var item=Item(owner,part);Wear(owner,torso,item,part,true);
        item.ArmourCoverage!.Single().Durability=.4f;
        var store=new ItemStorageService();store.StoreItem(item);
        var body=new CelestialBodyState();
        var hit=new PhysicalMeleeContact(owner,torso,VoxelAddress.FromAbsolute(0,2,3,Size).Center,0);
        PhysicalEquipmentDrops.ApplyArmourDamage(body,hit,new[]{item.ItemId},Array.Empty<ArmourBreakEntry>(),Size,10,store,_=>1000);
        Assert.That(part.Durability.Current01,Is.EqualTo(.4).Within(1e-6));
        Assert.That(item.PhysicalLifecycleState,Is.EqualTo(LifecycleState.Damaged));
        Assert.That(body.PlacedObjects,Is.Empty);
    }

    [Test]
    public void SeveranceRetainsNonArmourAndProcessesLostDescendantEquipment()
    {
        var creature=new Character{Id=EntityId.New()};
        var torso=Body(BodyPartType.Torso);var arm=Body(BodyPartType.UpperArm);
        var forearm=Body(BodyPartType.LowerArm);var hand=Body(BodyPartType.Hand);
        creature.SetBodyParts(new[]{torso,arm,forearm,hand});
        var pa=Part();var pr=Part();var armour=Item(creature,pa);var ring=Item(creature,pr);
        Wear(creature,arm,armour,pa,true);Wear(creature,hand,ring,pr,false);
        var store=new ItemStorageService();store.StoreItems(new[]{armour,ring});
        arm.IsSevered=true;
        var report=new SeveranceService(new EquipService()).ProcessSeverance(creature,arm,null);
        Assert.That(report.DetachedWornItems.Single().ItemId,Is.EqualTo(armour.ItemId));
        var world=new CelestialBodyState();
        var hit=new PhysicalMeleeContact(creature,arm,VoxelAddress.FromAbsolute(-1,2,3,Size).Center,0);
        PhysicalCombatDrops.PlaceSeverance(world,hit,report,Size,42,store);
        PhysicalCombatDrops.PlaceSeverance(world,hit,report,Size,42,store);
        Assert.That(world.PlacedObjects,Has.Count.EqualTo(2));
        Assert.That(world.DroppedItems.Single().ItemId,Is.EqualTo(ring.ItemId));
        Assert.That(ring.OwnerCharacterId,Is.Null);
        Assert.That(pr.Durability.Current01,Is.EqualTo(1));
        Assert.That(hand.WornItems,Is.Empty);
        Assert.That(armour.PhysicalLifecycleState,Is.EqualTo(LifecycleState.Destroyed));
        Assert.That(creature.OwnedItemIds,Is.Empty);
    }
    [Test]
    public void BrokenContainerComponentEjectsIntactNestedContentsBeforeScrap()
    {
        var creature=new Character{Id=EntityId.New()};
        var arm=Body(BodyPartType.UpperArm);creature.SetBodyParts(new[]{arm});
        var shell=Part();var childPart=Part();
        var bag=Item(creature,shell);var child=Item(creature,childPart);
        Wear(creature,arm,bag,shell,true);
        child.Parts.Add(childPart.PartId,childPart);creature.AddOwnedItem(child.ItemId);
        shell.Compartment=new Compartment{SourcePartId=shell.PartId,MaxVolume=10,MaxWeight=10};
        shell.Compartment.Contents.Add(child.ItemId);
        var storage=new ItemStorageService();storage.StoreItems(new[]{bag,child});
        var world=new CelestialBodyState();
        var hit=new PhysicalMeleeContact(creature,arm,VoxelAddress.FromAbsolute(-1,2,3,Size).Center,0);
        PhysicalEquipmentDrops.ApplyArmourDamage(world,hit,new[]{bag.ItemId},
            new[]{new ArmourBreakEntry{BrokenPartId=shell.PartId}},Size,42,storage,_=>1000);
        Assert.That(world.PlacedObjects.Single().IsScrap,Is.True);
        Assert.That(world.DroppedItems.Single().ItemId,Is.EqualTo(child.ItemId));
        Assert.That(storage.GetItem(child.ItemId),Is.SameAs(child));
        Assert.That(child.OwnerCharacterId,Is.Null);
        Assert.That(shell.Compartment.Contents,Is.Empty);
        Assert.That(creature.OwnedItemIds,Is.Empty);
    }

    [Test]
    public void ForeignNestedOwnerRejectsWholeDropBeforeMutation()
    {
        var creature=new Character{Id=EntityId.New()};
        var shell=Part();var bag=Item(creature,shell);
        bag.Parts.Add(shell.PartId,shell);creature.AddOwnedItem(bag.ItemId);
        var childPart=Part();var child=Item(creature,childPart);
        child.OwnerCharacterId=EntityId.New();child.Parts.Add(childPart.PartId,childPart);
        shell.Compartment=new Compartment{SourcePartId=shell.PartId};
        shell.Compartment.Contents.Add(child.ItemId);
        var storage=new ItemStorageService();storage.StoreItems(new[]{bag,child});
        var world=new CelestialBodyState();
        Assert.That(PhysicalEquipmentDrops.DropItemTree(world,creature,bag.ItemId,
            VoxelAddress.FromAbsolute(-1,2,3,Size).Center,Size,storage),Is.False);
        Assert.That(bag.OwnerCharacterId,Is.EqualTo(creature.Id));
        Assert.That(creature.OwnsItem(bag.ItemId),Is.True);
        Assert.That(shell.Compartment.Contents,Does.Contain(child.ItemId));
        Assert.That(world.DroppedItems,Is.Empty);
    }
}
