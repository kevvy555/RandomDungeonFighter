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
    public void UndergroundCameraUsesLocalCellAndLegacyHeading()
    {
        var position = new SpatialCoordinate(1,2,3,4,5,6);
        var mapper = new RenderCoordinateMapper(position,8);
        var player = new PhysicalPlayerView(position,PhysicalMovementContext.Underground,0,(0,0,0));
        var pose = WorldCameraPose.Resolve(player,mapper,null);
        Assert.That(pose.Position,Is.EqualTo(new Vector3(0,.5f,0)));
        Assert.That(pose.Target,Is.EqualTo(new Vector3(0,.5f,1)));
    }
}
