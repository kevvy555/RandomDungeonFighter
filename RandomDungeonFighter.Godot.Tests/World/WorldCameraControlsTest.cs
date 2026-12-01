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
