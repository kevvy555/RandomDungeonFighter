using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

namespace RandomDungeonFighter.Godot.Tests.Creatures;

public sealed class JointPoseMappingTest
{
    [Test]
    public void PoseUsesUprightAxesAndNormalizedTorsoOffset()
    {
        var pose = JointPoseMapping.Resolve(new PartPose(.3f, .5f, -.25f, .4f, .2f, -.1f), null, 2);
        Assert.That(pose.Rotation.X, Is.EqualTo(-.4f).Within(.0001));
        Assert.That(pose.Rotation.Y, Is.EqualTo(.5f).Within(.0001));
        Assert.That(pose.Rotation.Z, Is.EqualTo(-.1f).Within(.0001));
        Assert.That(pose.Translation.X, Is.EqualTo(1));
        Assert.That(pose.Translation.Z, Is.EqualTo(.5f));
    }

    [Test]
    public void JointLimitsAreReusedAndNonFiniteInputsAreSafe()
    {
        var limits = JointConstraint.HumanoidDefaults[BodyPartType.Head];
        var pose = JointPoseMapping.Resolve(new PartPose(10, float.NaN, 0, 10, 10, 10), limits, 1);
        Assert.That(pose.Rotation.X, Is.EqualTo(-limits.MaxPitchRadians));
        Assert.That(pose.Rotation.Y, Is.EqualTo(limits.MaxRotationRadians + limits.MaxYawRadians));
        Assert.That(pose.Rotation.Z, Is.EqualTo(limits.MaxRollRadians));
        Assert.That(pose.Translation.X, Is.Zero);
    }
}
