using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class WorldCameraPoseTest
{
    [Test]
    public void SurfaceCameraUsesRadialUpAtEquator()
    {
        var center = new SpatialCoordinate(0,0,0,0,0,0);
        var position = SpatialCoordinateMath.Translate(center,8,8,0,0);
        var body = new CelestialBodyVisual(Guid.NewGuid(),"Moon",42,center,8,Colors.Gray);
        var player = new PhysicalPlayerView(position,PhysicalMovementContext.Surface,0,(0,0,0));
        var mapper = new RenderCoordinateMapper(position,8);
        var pose = WorldCameraPose.Resolve(player,mapper,body);
        Assert.That(pose.Up,Is.EqualTo(Vector3.Right));
        Assert.That(pose.Target.X,Is.EqualTo(.7f));
        Assert.That(pose.Position.Y,Is.EqualTo(-5).Within(.0001));
    }

    [Test]
    public void UndergroundCameraFollowsFullBodyFromAboveAndBehind()
    {
        var position = new SpatialCoordinate(1,2,3,4,5,6);
        var mapper = new RenderCoordinateMapper(position,8);
        var player = new PhysicalPlayerView(position,PhysicalMovementContext.Underground,0,(0,0,0));
        var pose = WorldCameraPose.Resolve(player,mapper,null);
        Assert.That(pose.Position,Is.EqualTo(new Vector3(0,3.2f,-1.8f)));
        Assert.That(pose.Target,Is.EqualTo(Vector3.Zero));
        Assert.That(pose.Up,Is.EqualTo(Vector3.Up));
        var turned=WorldCameraPose.Resolve(player with { FacingAngle=MathF.PI/2 },mapper,null);
        Assert.That(turned.Position.X,Is.EqualTo(-1.8f).Within(.0001f));
        Assert.That(turned.Position.Y,Is.EqualTo(3.2f));
        Assert.That(turned.Position.Z,Is.EqualTo(0).Within(.0001f));
    }
    [Test]
    public void UndergroundMouseTargetsPlayerPlaneRatherThanCameraDirection()
    {
        var player=new Vector3(4,2,5);
        var camera=player+new Vector3(0,3.2f,-1.8f);
        var target=player+new Vector3(2,0,1);
        var aim=WorldCameraPose.UndergroundAim(camera,(target-camera).Normalized(),player,Vector3.Back);
        Assert.That(aim.X,Is.EqualTo(2/MathF.Sqrt(5)).Within(.0001f));
        Assert.That(aim.Y,Is.Zero);
        Assert.That(aim.Z,Is.EqualTo(1/MathF.Sqrt(5)).Within(.0001f));
        Assert.That(WorldCameraPose.UndergroundAim(camera,Vector3.Up,player,Vector3.Back),Is.EqualTo(Vector3.Back));
        Assert.That(WorldCameraPose.UndergroundAim(camera,(player-camera).Normalized(),player,Vector3.Back),Is.EqualTo(Vector3.Back));
    }
    [Test]
    public void FirstPersonLooksFromActorWhileThirdPersonOrbitsAtSamePitch()
    {
        var position=new SpatialCoordinate(1,2,3,4,5,6);
        var mapper=new RenderCoordinateMapper(position,8);
        var player=new PhysicalPlayerView(position,PhysicalMovementContext.Underground,0,(0,0,0));
        var first=WorldCameraPose.Resolve(player,mapper,null,true,.3f);
        Assert.That(first.Position,Is.EqualTo(Vector3.Zero));
        Assert.That(first.Target.Y,Is.EqualTo(MathF.Sin(.3f)).Within(.0001f));
        Assert.That(first.Target.Z,Is.EqualTo(MathF.Cos(.3f)).Within(.0001f));
        var third=WorldCameraPose.Resolve(player,mapper,null,false,.3f);
        Assert.That(third.Target,Is.EqualTo(Vector3.Zero));
        Assert.That(third.Position.Y,Is.GreaterThan(0));
        Assert.That(third.Position.Z,Is.LessThan(-1.8f));
        Assert.That(WorldCameraPose.LookDirection(0,-.3f).Y,Is.LessThan(0));
    }

    [TestCase(8,0,0)]
    [TestCase(0,8,0)]
    [TestCase(0,0,8)]
    [TestCase(0,0,-8)]
    public void SurfaceFirstPersonFollowsRadialUpAndFullHeading(int x,int y,int z)
    {
        var center=new SpatialCoordinate(0,0,0,0,0,0);
        var position=SpatialCoordinateMath.Translate(center,8,x,y,z);
        var body=new CelestialBodyVisual(Guid.NewGuid(),"Moon",42,center,8,Colors.Gray);
        var player=new PhysicalPlayerView(position,PhysicalMovementContext.Surface,0,(0,0,0));
        var mapper=new RenderCoordinateMapper(position,8);
        var first=WorldCameraPose.Resolve(player,mapper,body,true);
        var forward=(first.Target-first.Position).Normalized();
        var right=forward.Cross(first.Up).Normalized();
        Assert.That(first.Position.Dot(first.Up),Is.EqualTo(.35f).Within(.0001f));
        Assert.That(forward.Dot(first.Up),Is.EqualTo(0).Within(.0001f));
        var turned=WorldCameraPose.Resolve(player with {FacingAngle=MathF.PI/2},mapper,body,true);
        Assert.That((turned.Target-turned.Position).Normalized().Dot(right),Is.EqualTo(1).Within(.0001f));
        var reversed=WorldCameraPose.Resolve(player with {FacingAngle=MathF.PI},mapper,body,true);
        Assert.That((reversed.Target-reversed.Position).Normalized().Dot(forward),Is.EqualTo(-1).Within(.0001f));
        var pitched=WorldCameraPose.Resolve(player,mapper,body,true,.4f);
        Assert.That((pitched.Target-pitched.Position).Normalized().Dot(first.Up),Is.EqualTo(MathF.Sin(.4f)).Within(.0001f));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CandidateCameraProjectsSharedAnatomicalEyesAtAuthoritativeScale(bool surface)
    {
        var character=new Character();
        var species=InitialSpeciesData.Human.Definition;
        character.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(character.BodyParts);
        var snapshot=PhysicalRigSnapshot.Create(character,layout,species,null,
            calibration:new PhysicalAnatomyCalibration(3));
        var position=new SpatialCoordinate(1,0,0,.5f,.5f,.5f);
        var center=new SpatialCoordinate(0,0,0,0,0,0);
        var body=surface?new CelestialBodyVisual(Guid.NewGuid(),"Moon",42,center,8,Colors.Gray):null;
        var player=new PhysicalPlayerView(position,surface?PhysicalMovementContext.Surface:PhysicalMovementContext.Underground,.7f,(0,0,0));
        var mapper=new RenderCoordinateMapper(position,8,2);
        var frame=WorldCameraPose.ActorFrame(player,mapper,body);
        var eye=frame.ProjectRigPoint(snapshot.EyeAnchor(),snapshot.Scale*mapper.UnitsPerTile);
        var first=WorldCameraPose.Resolve(player,mapper,body,true,0,snapshot);
        var pitched=WorldCameraPose.Resolve(player,mapper,body,true,.4f,snapshot);
        Assert.That(first.Position.DistanceTo(eye),Is.LessThan(.00001f));
        Assert.That(pitched.Position.DistanceTo(eye),Is.LessThan(.00001f));
        Assert.That((pitched.Target-pitched.Position).Normalized().Dot(frame.Up),Is.EqualTo(MathF.Sin(.4f)).Within(.00001));
        Assert.That(first.Position.Dot(frame.Up),Is.GreaterThan(0));
        var legacy=PhysicalRigSnapshot.Create(character,layout,species,null);
        Assert.That(WorldCameraPose.Resolve(player,mapper,body,true,0,legacy),
            Is.EqualTo(WorldCameraPose.Resolve(player,mapper,body,true)));
    }

    [Test]
    public void EyeAnchorUsesVisibleEyeSurfacesAndProjectsIdenticallyToWorldRig()
    {
        var character=new Character();
        var species=InitialSpeciesData.Human.Definition;
        character.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var snapshot=PhysicalRigSnapshot.Create(character,CreatureRigLayout.Build(character.BodyParts),species,null,
            calibration:new PhysicalAnatomyCalibration(3));
        var eyes=snapshot.Joints.Where(j=>j.Visible&&j.Layout.Part.PartType==BodyPartType.Eye).ToArray();
        Assert.That(eyes.Length,Is.GreaterThan(0));
        var expected=eyes.Select(j=>System.Numerics.Vector3.Transform(new(0,0,.5f),j.MeshTransform))
            .Aggregate(System.Numerics.Vector3.Zero,(a,b)=>a+b)/eyes.Length;
        Assert.That(snapshot.EyeAnchor(),Is.EqualTo(expected));
        var frame=new WorldCameraPose(new Vector3(1,2,3),new Vector3(1,2,4),Vector3.Up);
        var result=frame.ProjectRigPoint(new(1,2,3),.5f);
        Assert.That(result,Is.EqualTo(new Vector3(1.5f,3,4.5f)));
    }
}
