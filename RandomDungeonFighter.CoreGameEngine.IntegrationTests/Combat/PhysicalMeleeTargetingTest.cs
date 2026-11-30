using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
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
    public void StalePoseCannotTargetDescendantAfterAncestorWasSevered()
    {
        BodyPartComponent Part(BodyPartType type,double height) =>
            new(EntityId.New(),new DefinitionId(type.ToString()),type,.2,height,.2);
        var creature=new Character{CollisionRadius=.45f};
        var torso=Part(BodyPartType.Torso,.5);
        var upper=Part(BodyPartType.UpperArm,.4);
        var lower=Part(BodyPartType.LowerArm,.4);
        var hand=Part(BodyPartType.Hand,.2);
        creature.SetBodyParts(new[]{torso,upper,lower,hand});
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var rig=PhysicalRigSnapshot.Create(creature,layout,null,null);
        var joint=rig.Joints.Single(j=>j.Layout.Part==hand);
        Assert.That(joint.Visible,Is.True);
        var relative=Vector3.Transform(Vector3.Zero,joint.MeshTransform)*rig.Scale;
        var center=P(0);
        var origin=SpatialCoordinateMath.Translate(center,Size,relative.X,-relative.Z,relative.Y);
        var body=new CelestialBodyState();body.SetRoom(0,2,3);
        var world=World(body);
        var candidate=new PhysicalMeleeCandidate(creature,center,0,rig);
        var before=PhysicalMeleeTargeting.FirstContact(world,body,origin,Vector3.UnitY,.01f,new[]{candidate});
        Assert.That(before?.Part,Is.SameAs(hand));
        upper.IsSevered=true;
        var after=PhysicalMeleeTargeting.FirstContact(world,body,origin,Vector3.UnitY,.01f,new[]{candidate});
        Assert.That(after,Is.Null);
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
    [Test]
    public void CorpseStackOccludesLivingTargetAndStaleLivingPoseCannotHitDeadTarget()
    {
        var body=new CelestialBodyState();
        for(var x=-1;x<=2;x++)body.SetRoom(x,2,3);
        var target=Target(1);
        for(var i=0;i<2;i++)
        {
            var corpse=new MonsterInstance{IsDead=true,IsActive=true,State=MonsterState.Dead};
            corpse.SetPhysicalLocation(P(0),0,0,Size);body.DeadMonsters.Add(corpse);
        }
        var world=World(body);
        Assert.That(PhysicalMeleeTargeting.FirstContact(world,body,P(-1),Vector3.UnitX,3,new[]{target}),Is.Null);
        body.DeadMonsters[1].IsActive=false;
        Assert.That(PhysicalMeleeTargeting.FirstContact(world,body,P(-1),Vector3.UnitX,3,new[]{target})?.Creature,Is.SameAs(target.Creature));
        target.Creature.IsDead=true;target.Creature.DeathState=new DeathState{IsDead=true};
        Assert.That(PhysicalMeleeTargeting.FirstContact(world,body,P(-1),Vector3.UnitX,3,new[]{target}),Is.Null);
    }

    [Test]
    public void CorpseRigBottomUsesSameSupportEnvelopeAsLivingActor()
    {
        var target=Target(0);
        target.Creature.IsDead=true;
        var rig=PhysicalRigSnapshot.Create(target.Creature,target.Rig.Layout,null,null);
        var joint=rig.Joints.Single();
        var bottom=new[]{-.5f,.5f}.SelectMany(x=>new[]{-.5f,.5f}.SelectMany(y=>
            new[]{-.5f,.5f}.Select(z=>Vector3.Transform(new Vector3(x,y,z),joint.MeshTransform).Y))).Min();
        Assert.That(bottom*rig.Scale,Is.EqualTo(-target.Creature.CollisionRadius).Within(1e-5));
    }
}
