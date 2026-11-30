using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;
using RandomDungeonFighter.CoreGameEngine.Gameplay;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

public sealed class PhysicalMeleeTargetingTest
{
    private const int Size=8;
    private static SpatialCoordinate P(int x,int y=2,int z=3)=>VoxelAddress.FromAbsolute(x,y,z,Size).Center;
    private static PhysicalMeleeCandidate Target(int x,int y=2,int z=3)
    {
        var creature=new Character { CollisionRadius=.35f };
        creature.SetBodyParts(new[]{new BodyPartComponent(EntityId.New(),new DefinitionId("torso"),
            BodyPartType.Torso,.4,1,.4)});
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        return new(creature,P(x,y,z),0,PhysicalRigSnapshot.Create(creature,layout,null,null));
    }
    private static WorldVolumeQueries World(CelestialBodyState body)=>
        new(Size,a=>new CelestialSegmentVolume(a,Size,new SphereRegionShape(0,0,0,10),body));

    [Test]
    public void ClosestBodyPartWinsAcrossSegmentBoundary()
    {
        var body=new CelestialBodyState();
        for(var x=-2;x<=2;x++)body.SetRoom(x,2,3);
        var near=Target(0);var far=Target(1);
        var hit=PhysicalMeleeTargeting.FirstContact(World(body),body,P(-1),Vector3.UnitX,3,new[]{far,near});
        Assert.That(hit?.Creature,Is.SameAs(near.Creature));
        Assert.That(hit?.Part,Is.SameAs(near.Creature.BodyParts.Single()));
    }

    [Test]
    public void WallDifferentElevationAndInsufficientReachRejectContacts()
    {
        var body=new CelestialBodyState();body.SetRoom(-1,2,3);body.SetRoom(1,2,3);
        var world=World(body);var target=Target(1);
        Assert.That(PhysicalMeleeTargeting.FirstContact(world,body,P(-1),Vector3.UnitX,3,new[]{target}),Is.Null);
        body.SetRoom(0,2,3);
        Assert.That(PhysicalMeleeTargeting.FirstContact(world,body,P(-1),Vector3.UnitX,.5f,new[]{target}),Is.Null);
        Assert.That(PhysicalMeleeTargeting.FirstContact(world,body,P(-1),Vector3.UnitX,3,new[]{Target(1,2,4)}),Is.Null);
        target.Creature.IsActive=false;
        Assert.That(PhysicalMeleeTargeting.FirstContact(world,body,P(-1),Vector3.UnitX,3,new[]{target}),Is.Null);
    }

    [Test]
    public void PickupMustBeAimedAndWithinUnobstructedPhysicalReach()
    {
        var body=new CelestialBodyState();
        body.SetRoom(-1,2,3);body.SetRoom(0,2,3);body.SetRoom(1,2,3);
        var world=World(body);
        Assert.That(PhysicalWorldInteraction.TryContact(world,body,P(-1),Vector3.UnitX,P(0),.2f,1.5f,out _),Is.True);
        Assert.That(PhysicalWorldInteraction.TryContact(world,body,P(-1),Vector3.UnitY,P(0),.2f,1.5f,out _),Is.False);
        Assert.That(PhysicalWorldInteraction.TryContact(world,body,P(-1),Vector3.UnitX,P(1),.2f,1.5f,out _),Is.False);
        var blocked=new CelestialBodyState();blocked.SetRoom(-1,2,3);blocked.SetRoom(1,2,3);
        Assert.That(PhysicalWorldInteraction.TryContact(World(blocked),blocked,P(-1),Vector3.UnitX,P(1),.2f,3,out _),Is.False);
    }

    [Test]
    public void CorpseDamageConsumesIntegrityOnlyWhileActive()
    {
        var c=new Character{IsDead=true,DeathState=new DeathState{IsDead=true}};
        PhysicalCorpseDamage.Apply(c,20);
        Assert.That(c.DeathState!.CorpseIntegrity,Is.EqualTo(30));
        PhysicalCorpseDamage.Apply(c,30);
        PhysicalCorpseDamage.Apply(c,30);
        Assert.That(c.IsActive,Is.False);
        Assert.That(c.DeathState.HitCount,Is.EqualTo(2));
    }

    [Test]
    public void DetachedLimbRetainsCanonicalCoordinatesAndDimensions()
    {
        var limb=new PlacedObject{ObjectId=Guid.NewGuid(),PhysicalPosition=P(-9,2,3),
            PhysicalWidth=.2,PhysicalHeight=.4,PhysicalDepth=.1};
        var restored=PlacedObjectMapper.Deserialize(PlacedObjectMapper.Serialize(limb));
        Assert.That(restored.ObjectId,Is.EqualTo(limb.ObjectId));
        Assert.That(restored.PhysicalPosition,Is.EqualTo(limb.PhysicalPosition));
        Assert.That(restored.PhysicalHeight,Is.EqualTo(.4));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SeveredArmReleasesDescendantGripWithoutDuplicatingWorldItem(bool sharedGrip)
    {
        BodyPartComponent Part(BodyPartType type) =>
            new(EntityId.New(),new DefinitionId(type.ToString()),type,.2,.3,.2);
        var creature=new Character();
        var torso=Part(BodyPartType.Torso);
        var upper=Part(BodyPartType.UpperArm);
        var lower=Part(BodyPartType.LowerArm);
        var hand=Part(BodyPartType.Hand);
        var otherUpper=Part(BodyPartType.UpperArm);
        var otherLower=Part(BodyPartType.LowerArm);
        var otherHand=Part(BodyPartType.Hand);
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
        Assert.That(body.DroppedItems.Count,Is.EqualTo(sharedGrip?0:1));
        Assert.That(creature.OwnsItem(id),Is.EqualTo(sharedGrip));
        Assert.That(item.OwnerCharacterId,Is.EqualTo(sharedGrip?(EntityId?)creature.Id:null));
        if(!sharedGrip)Assert.That(body.DroppedItems.Single().Position,Is.EqualTo(P(0)));
        else Assert.That(otherHand.HeldItemId,Is.EqualTo(id));
    }
}
