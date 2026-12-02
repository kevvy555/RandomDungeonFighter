using Godot;
using NUnit.Framework;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class WorldCameraControlsTest
{
    [Test]
    public void CapturedCameraRestoresAcrossPresentationRecreationWithoutChangingWorldPose()
    {
        var before=new WorldCameraControls();
        before.Adjust(1,-1,1,.25f);before.ZoomStep(1);
        var pose=new WorldCameraPose(Vector3.Zero,Vector3.Forward,Vector3.Up);
        var after=new WorldCameraControls();
        after.Restore(before.Capture());
        Assert.That(after.Apply(pose),Is.EqualTo(before.Apply(pose)));
        Assert.That(after.FieldOfView,Is.EqualTo(before.FieldOfView));
        Assert.Throws<ArgumentException>(()=>after.Restore(new(float.NaN,0,75)));
        Assert.That(new WorldCameraControls().FieldOfView,Is.EqualTo(75));
    }

    [Test]
    public void WheelZoomIsBoundedAndDoesNotChangePose()
    {
        var controls=new WorldCameraControls();
        var pose=new WorldCameraPose(Vector3.Zero,Vector3.Forward,Vector3.Up);
        for(var i=0;i<40;i++)controls.ZoomStep(1);
        Assert.That(controls.FieldOfView,Is.EqualTo(30));
        for(var i=0;i<40;i++)controls.ZoomStep(-1);
        Assert.That(controls.FieldOfView,Is.EqualTo(100));
        Assert.That(controls.Apply(pose),Is.EqualTo(pose));
        Assert.Throws<ArgumentOutOfRangeException>(()=>controls.ZoomStep(0));
    }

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
    [Test]
    public void CinematicOrbitsActorWithoutChangingNormalCameraAndDolliesClose()
    {
        var controls=new WorldCameraControls();
        var actor=new WorldCameraPose(new(2,3,4),new(2,3,5),Vector3.Up);
        var normal=controls.Capture();
        controls.ToggleCinematic();
        Assert.That(controls.Cinematic,Is.True);
        var behind=controls.Orbit(actor,2);
        controls.OrbitMouse(MathF.PI/WorldCameraControls.MouseSensitivity,0);
        var front=controls.Orbit(actor,2);
        Assert.That(front.Target,Is.EqualTo(actor.Position));
        Assert.That(behind.Position.Z,Is.LessThan(actor.Position.Z));
        Assert.That(front.Position.Z,Is.GreaterThan(actor.Position.Z));
        Assert.That(front.Position.DistanceTo(actor.Position),Is.EqualTo(behind.Position.DistanceTo(actor.Position)).Within(.0001f));
        for(var i=0;i<40;i++)controls.ZoomStep(1);
        Assert.That(controls.OrbitDistance,Is.EqualTo(.22f));
        Assert.That(controls.Orbit(actor,2).Position.DistanceTo(actor.Position),Is.EqualTo(.44f).Within(.0001f));
        Assert.That(controls.FieldOfView,Is.EqualTo(normal.FieldOfView));
        for(var i=0;i<40;i++)controls.ZoomStep(-1);
        Assert.That(controls.OrbitDistance,Is.EqualTo(8));
        controls.ToggleCinematic();
        Assert.That(controls.Cinematic,Is.False);
        Assert.That(controls.Capture(),Is.EqualTo(normal));
        controls.ToggleCinematic();
        controls.TogglePerspective();
        Assert.That(controls.Cinematic,Is.False);
        Assert.That(controls.FirstPerson,Is.True);
        controls.ToggleCinematic();
        Assert.That(controls.Cinematic,Is.False);
    }

    [Test]
    public void CinematicUsesRadialUpAndBoundsElevation()
    {
        var controls=new WorldCameraControls();
        var actor=new WorldCameraPose(Vector3.Zero,Vector3.Forward,Vector3.Right);
        controls.ToggleCinematic();
        controls.OrbitMouse(0,100000);
        var top=controls.Orbit(actor,1);
        Assert.That(top.Position.X,Is.GreaterThan(1));
        Assert.That(top.Position.Cross(actor.Up).Length(),Is.GreaterThan(.01f));
        controls.OrbitMouse(0,-100000);
        Assert.That(controls.Orbit(actor,1).Position.Dot(actor.Up),Is.EqualTo(0).Within(.0001f));
    }

    [Test]
    public void PerspectiveAndMousePitchSurviveCameraRecreation()
    {
        var controls=new WorldCameraControls();
        Assert.That(controls.FirstPerson,Is.False);
        controls.TogglePerspective();
        controls.LookVertical(-100);
        Assert.That(controls.LookPitch,Is.EqualTo(.3f).Within(.0001f));
        var restored=new WorldCameraControls();restored.Restore(controls.Capture());
        Assert.That(restored.FirstPerson,Is.True);
        Assert.That(restored.LookPitch,Is.EqualTo(controls.LookPitch));
        restored.LookVertical(-10000);Assert.That(restored.LookPitch,Is.EqualTo(1.25f));
        restored.LookVertical(10000);Assert.That(restored.LookPitch,Is.EqualTo(-1.25f));
        restored.TogglePerspective();Assert.That(restored.FirstPerson,Is.False);
    }
}
