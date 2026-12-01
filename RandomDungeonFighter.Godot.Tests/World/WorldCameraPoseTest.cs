using Godot;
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
}
