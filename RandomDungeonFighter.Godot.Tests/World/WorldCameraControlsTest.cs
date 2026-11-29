using Godot;
using NUnit.Framework;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class WorldCameraControlsTest
{
    [Test]
    public void InspectionRotatesAndZoomsWithoutMovingCameraAndResetRestoresPose()
    {
        var controls=new WorldCameraControls();
        var original=new WorldCameraPose(Vector3.Zero,Vector3.Forward,Vector3.Up);
        controls.Adjust(1,1,1,.5f);
        var changed=controls.Apply(original);
        Assert.That(changed.Position,Is.EqualTo(original.Position));
        Assert.That(changed.Target,Is.Not.EqualTo(original.Target));
        Assert.That(controls.FieldOfView,Is.LessThan(75));
        controls.Reset();
        Assert.That(controls.Apply(original),Is.EqualTo(original));
        Assert.That(controls.FieldOfView,Is.EqualTo(75));
    }
}
