using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

public sealed class PhysicalWeaponTargetingTest
{
    private const int Size=8;
    private static SpatialCoordinate P(int x,int y=2,int z=3)=>VoxelAddress.FromAbsolute(x,y,z,Size).Center;
    private static WorldVolumeQueries World(CelestialBodyState body)
        =>new(Size,a=>new CelestialSegmentVolume(a,Size,new SphereRegionShape(0,0,0,10),body));
    private static PhysicalMeleeCandidate Actor(SpatialCoordinate p)
    {
        var actor=new Character{CollisionRadius=.35f};
        actor.SetBodyParts(new[]{new BodyPartComponent(EntityId.New(),new DefinitionId("torso"),
            BodyPartType.Torso,.4,1,.4)});
        return new(actor,p,0,PhysicalRigSnapshot.Create(actor,CreatureRigLayout.Build(actor.BodyParts),null,null));
    }
    // Fixture boxes are specified in world tile offsets, then converted to rig
    // metres exactly as the production held assembly would be.
    private static PhysicalHeldWeaponPose Weapon(PhysicalRigSnapshot rig,Vector3 center,Vector3 size,EntityId? id=null)
        =>new(EntityId.New(),Vector3.Zero,new[]{new PhysicalHeldWeaponPart(id??EntityId.New(),
            Matrix4x4.CreateScale(size/rig.Scale)*Matrix4x4.CreateTranslation(center/rig.Scale))});
    private static readonly PhysicalRigFrame Frame=PhysicalRigFrame.Underground(MathF.PI/2);
    private static PhysicalWeaponContact? Hit(CelestialBodyState body,PhysicalMeleeCandidate actor,
        PhysicalHeldWeaponPose weapon,params PhysicalMeleeCandidate[] targets)
        =>PhysicalWeaponTargeting.FirstContact(World(body),body,actor.Position,Frame,actor.Rig,weapon,targets);

    [Test]
    public void ActualOffAxisWeaponBoxHitsCreatureAndReturnsComponentWitness()
    {
        var body=new CelestialBodyState();
        for(var x=-1;x<=2;x++)for(var y=1;y<=3;y++)body.SetRoom(x,y,3);
        var actor=Actor(P(-1));
        var target=Actor(SpatialCoordinateMath.Translate(P(0),Size,0,.25,0));
        var id=EntityId.New();
        var weapon=Weapon(actor.Rig,new(.25f,0,1),new(.3f,.2f,.45f),id);
        var hit=Hit(body,actor,weapon,target);
        Assert.That(hit?.Creature?.Creature,Is.SameAs(target.Creature));
        Assert.That(hit?.WeaponPartId,Is.EqualTo(id));
        var delta=PhysicalSight.Difference(hit!.Position,actor.Position,Size);
        var local=Frame.ToRig(delta)/actor.Rig.Scale;
        Assert.That(Matrix4x4.Invert(weapon.Parts[0].MeshTransform,out var inverse),Is.True);
        var unit=Vector3.Abs(Vector3.Transform(local,inverse));
        Assert.That(unit.X,Is.LessThanOrEqualTo(.5001f));
        Assert.That(unit.Y,Is.LessThanOrEqualTo(.5001f));
        Assert.That(unit.Z,Is.LessThanOrEqualTo(.5001f));
        Assert.That(PhysicalMeleeTargeting.FirstContact(World(body),body,actor.Position,Vector3.UnitX,2,new[]{target}),Is.Null);
    }

    [Test]
    public void TargetOnCenterRayButOutsideWeaponGeometryIsNotHit()
    {
        var body=new CelestialBodyState();
        for(var x=-1;x<=2;x++)for(var y=1;y<=3;y++)body.SetRoom(x,y,3);
        var actor=Actor(P(-1));var target=Actor(P(0));
        var weapon=Weapon(actor.Rig,new(.6f,0,1),new(.1f,.2f,.4f));
        Assert.That(PhysicalMeleeTargeting.FirstContact(World(body),body,actor.Position,Vector3.UnitX,2,new[]{target}),Is.Not.Null);
        Assert.That(Hit(body,actor,weapon,target),Is.Null);
    }

    [Test]
    public void ActualWeaponComponentContactsRockBeforeCreatureAcrossSegment()
    {
        var body=new CelestialBodyState();body.SetRoom(-1,2,3);body.SetRoom(1,2,3);
        var actor=Actor(P(-1));var target=Actor(P(1));
        var weapon=Weapon(actor.Rig,new(0,0,.6f),new(.2f,.2f,.6f));
        var hit=Hit(body,actor,weapon,target);
        Assert.That(hit?.Terrain,Is.EqualTo(VoxelAddress.FromAbsolute(0,2,3,Size)));
        Assert.That(hit?.Creature,Is.Null);
        Assert.That(hit?.Distance,Is.EqualTo(.5f).Within(.001));
        var behind=Weapon(actor.Rig,new(0,0,2),new(.2f,.2f,.3f));
        Assert.That(Hit(body,actor,behind,target),Is.Null,"Empty gap cannot strike the wall or creature behind it");
    }

    [Test]
    public void DoorPanelContactPrecedesCreatureAndDestroyedDoorNoLongerBlocks()
    {
        var body=new CelestialBodyState();
        for(var x=-1;x<=2;x++)body.SetRoom(x,2,3);
        var door=new DoorInstance(EntityId.New())
        {
            Position=new SpatialCoordinate(0,2,3,0,0,0),Width=1,
            FaceDirection=CardinalDirection.East,HingeSide=DoorHingeSide.Left,
            SwingDirection=DoorSwingDirection.Left,MaxSwingDegrees=90
        };
        body.Doors.AddDoor(door);
        var panel=PhysicalDoorPanel.FromDoor(door,Size);
        var middle=SpatialCoordinateMath.Translate(panel.Hinge,Size,panel.DirectionX*.5,panel.DirectionY*.5,.5);
        var actor=Actor(SpatialCoordinateMath.Translate(middle,Size,-.5,0,0));
        var target=Actor(SpatialCoordinateMath.Translate(middle,Size,.5,0,0));
        var weapon=Weapon(actor.Rig,new(0,0,.65f),new(.1f,.1f,.9f));
        var hit=Hit(body,actor,weapon,target);
        Assert.That(hit?.Door,Is.SameAs(door));
        Assert.That(hit?.Creature,Is.Null);
        door.State=DoorState.Destroyed;
        Assert.That(Hit(body,actor,weapon,target)?.Creature?.Creature,Is.SameAs(target.Creature));
    }

    [Test]
    public void RadialFrameUsesSameWeaponWitnessProjection()
    {
        var body=new CelestialBodyState();
        for(var z=3;z<=5;z++)body.SetRoom(0,2,z);
        var actor=Actor(P(0));var target=Actor(P(0,2,4));
        var frame=new PhysicalRigFrame(Vector3.UnitY,Vector3.UnitX,Vector3.UnitZ);
        var weapon=Weapon(actor.Rig,new(0,0,1),new(.2f,.2f,.5f));
        var hit=PhysicalWeaponTargeting.FirstContact(World(body),body,actor.Position,frame,actor.Rig,weapon,new[]{target});
        Assert.That(hit?.Creature?.Creature,Is.SameAs(target.Creature));
        Assert.That(hit?.Distance,Is.EqualTo(.75f).Within(.00001f));
        // Validate the witness against the actual box, not just a broad range.
        var local=frame.ToRig(PhysicalSight.Difference(hit!.Position,actor.Position,Size))/actor.Rig.Scale;
        Assert.That(Matrix4x4.Invert(weapon.Parts[0].MeshTransform,out var inverse),Is.True);
        var unit=Vector3.Abs(Vector3.Transform(local,inverse));
        Assert.That(Math.Max(unit.X,Math.Max(unit.Y,unit.Z)),Is.LessThanOrEqualTo(.5001f));
    }

    [Test]
    public void EarlierStrikeSampleWinsOverLaterImpactAndMissingSamplesMiss()
    {
        var body=new CelestialBodyState();
        for(var x=-1;x<=2;x++)for(var y=1;y<=3;y++)body.SetRoom(x,y,3);
        var actor=Actor(P(-1));var target=Actor(P(0));
        var early=Weapon(actor.Rig,new(0,0,1),new(.2f,.2f,.5f));
        var late=Weapon(actor.Rig,new(.6f,0,1),new(.1f,.2f,.4f));
        var world=World(body);
        Assert.That(Hit(body,actor,late,target),Is.Null);
        var hit=PhysicalWeaponTargeting.FirstStrikeContact(world,body,actor.Position,Frame,
            new[]{(actor.Rig,early),(actor.Rig,late)},new[]{target});
        Assert.That(hit?.Creature?.Creature,Is.SameAs(target.Creature));
        Assert.That(hit?.WeaponPartId,Is.EqualTo(early.Parts[0].PartId));
        Assert.That(PhysicalWeaponTargeting.FirstStrikeContact(world,body,actor.Position,Frame,
            Array.Empty<(PhysicalRigSnapshot,PhysicalHeldWeaponPose)>(),new[]{target}),Is.Null);
    }

    [Test]
    public void EarlierWallContactCannotBeReplacedByLaterCreatureContact()
    {
        var body=new CelestialBodyState();
        for(var x=-1;x<=2;x++)body.SetRoom(x,2,3);
        body.SetRoom(-1,1,3);
        var actor=Actor(P(-1));var target=Actor(P(0));
        var early=Weapon(actor.Rig,new(.65f,0,0),new(.5f,.2f,.2f));
        var late=Weapon(actor.Rig,new(0,0,1),new(.2f,.2f,.5f));
        var world=World(body);
        Assert.That(Hit(body,actor,late,target)?.Creature?.Creature,Is.SameAs(target.Creature));
        var hit=PhysicalWeaponTargeting.FirstStrikeContact(world,body,actor.Position,Frame,
            new[]{(actor.Rig,early),(actor.Rig,late)},new[]{target});
        Assert.That(hit?.Terrain,Is.Not.Null);
        Assert.That(hit?.Creature,Is.Null);
    }
}
