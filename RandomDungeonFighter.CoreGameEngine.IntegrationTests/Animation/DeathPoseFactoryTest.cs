using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

[TestFixture]
public sealed class DeathPoseFactoryTest
{
    [Test]
    public void Create_Prone_ReturnsNonEmptyPose()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Prone);
        Assert.That(pose, Is.Not.Null);
        Assert.That(pose.AllPoses, Is.Not.Empty);
    }

    [Test]
    public void Create_Supine_ReturnsNonEmptyPose()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Supine);
        Assert.That(pose, Is.Not.Null);
        Assert.That(pose.AllPoses, Is.Not.Empty);
    }

    [Test]
    public void Create_Standing_ReturnsEmptyRestPose()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Standing);
        Assert.That(pose.AllPoses, Is.Empty,
            "Standing orientation should return the empty rest pose.");
    }

    [Test]
    public void Create_Prone_TorsoHasPositivePitch()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Prone);
        Assert.That(pose.TryGetPartPose(BodyPartType.Torso, 0, out var torsoPose), Is.True);
        Assert.That(torsoPose.PitchRadians, Is.GreaterThan(0f),
            "Prone torso pitch must be positive (face into floor).");
    }

    [Test]
    public void Create_Supine_TorsoHasNegativePitch()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Supine);
        Assert.That(pose.TryGetPartPose(BodyPartType.Torso, 0, out var torsoPose), Is.True);
        Assert.That(torsoPose.PitchRadians, Is.LessThan(0f),
            "Supine torso pitch must be negative (face toward sky).");
    }

    [Test]
    public void Create_Prone_ArmsAreSpreadOut()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Prone);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, 0, out var leftArm), Is.True);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, 1, out var rightArm), Is.True);

        // Arms should be spread out (non-zero, opposite-sign rotations).
        Assert.That(leftArm.RotationRadians, Is.Not.EqualTo(0f).Within(0.01f),
            "Left arm should have non-zero rotation in prone death pose.");
        Assert.That(rightArm.RotationRadians, Is.Not.EqualTo(0f).Within(0.01f),
            "Right arm should have non-zero rotation in prone death pose.");
        Assert.That(Math.Sign(leftArm.RotationRadians),
            Is.Not.EqualTo(Math.Sign(rightArm.RotationRadians)),
            "Left and right arms should rotate in opposite directions.");
    }

    [Test]
    public void Create_Supine_ArmsAreSpreadOut()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Supine);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, 0, out var leftArm), Is.True);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, 1, out var rightArm), Is.True);

        Assert.That(leftArm.RotationRadians, Is.Not.EqualTo(0f).Within(0.01f));
        Assert.That(rightArm.RotationRadians, Is.Not.EqualTo(0f).Within(0.01f));
        Assert.That(Math.Sign(leftArm.RotationRadians),
            Is.Not.EqualTo(Math.Sign(rightArm.RotationRadians)));
    }

    [Test]
    public void Create_Prone_LegsHavePositivePitch()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Prone);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var leftLeg), Is.True);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 1, out var rightLeg), Is.True);

        Assert.That(leftLeg.PitchRadians, Is.GreaterThan(0f),
            "Prone left leg must pitch positive (lying on floor).");
        Assert.That(rightLeg.PitchRadians, Is.GreaterThan(0f),
            "Prone right leg must pitch positive (lying on floor).");
    }

    [Test]
    public void Create_Supine_LegsHaveNegativePitch()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Supine);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var leftLeg), Is.True);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 1, out var rightLeg), Is.True);

        Assert.That(leftLeg.PitchRadians, Is.LessThan(0f),
            "Supine left leg must pitch negative (lying face-up).");
        Assert.That(rightLeg.PitchRadians, Is.LessThan(0f),
            "Supine right leg must pitch negative (lying face-up).");
    }

    [Test]
    public void Create_Prone_ArmPitchWithinProneConstraints()
    {
        var pose = DeathPoseFactory.Create(BodyOrientation.Prone);
        var constraint = JointConstraint.HumanoidProneDefaults[BodyPartType.UpperArm];

        pose.TryGetPartPose(BodyPartType.UpperArm, 0, out var leftArm);
        pose.TryGetPartPose(BodyPartType.UpperArm, 1, out var rightArm);

        Assert.That(leftArm.PitchRadians,
            Is.GreaterThanOrEqualTo(constraint.MinPitchRadians).And.LessThanOrEqualTo(constraint.MaxPitchRadians));
        Assert.That(rightArm.PitchRadians,
            Is.GreaterThanOrEqualTo(constraint.MinPitchRadians).And.LessThanOrEqualTo(constraint.MaxPitchRadians));
    }
}
