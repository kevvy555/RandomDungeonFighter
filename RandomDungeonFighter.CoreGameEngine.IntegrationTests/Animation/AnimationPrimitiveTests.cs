using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

[TestFixture]
public class AnimationTrackTests
{
    [Test]
    public void Evaluate_EmptyTrack_ReturnsZeroRotationAndOffset()
    {
        var track = new AnimationTrack { PartType = BodyPartType.UpperArm, SideIndex = 0 };

        var result = track.Evaluate(0.5f);

        Assert.That(result.PlaneRotationRadians, Is.EqualTo(0f));
        Assert.That(result.OffsetX, Is.EqualTo(0f));
        Assert.That(result.OffsetY, Is.EqualTo(0f));
    }

    [Test]
    public void Evaluate_SingleKeyframe_ReturnsThatKeyframeAtAnyTime()
    {
        var track = new AnimationTrack { PartType = BodyPartType.UpperArm, SideIndex = 0 };
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.UpperArm, SideIndex = 0,
            TimeSeconds = 0f, PlaneRotationRadians = 1.0f
        });

        var before = track.Evaluate(-1f);
        var at = track.Evaluate(0f);
        var after = track.Evaluate(5f);

        Assert.That(before.PlaneRotationRadians, Is.EqualTo(1.0f));
        Assert.That(at.PlaneRotationRadians, Is.EqualTo(1.0f));
        Assert.That(after.PlaneRotationRadians, Is.EqualTo(1.0f));
    }

    [Test]
    public void Evaluate_TwoKeyframes_InterpolatesLinearly()
    {
        var track = new AnimationTrack { PartType = BodyPartType.Hand, SideIndex = 1 };
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Hand, SideIndex = 1,
            TimeSeconds = 0f, PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Hand, SideIndex = 1,
            TimeSeconds = 1f, PlaneRotationRadians = 2f
        });

        var mid = track.Evaluate(0.5f);

        Assert.That(mid.PlaneRotationRadians, Is.EqualTo(1f).Within(0.001f));
    }

    [Test]
    public void Evaluate_BeforeFirstKeyframe_ReturnsFirstValue()
    {
        var track = new AnimationTrack { PartType = BodyPartType.LowerArm, SideIndex = 0 };
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.LowerArm, SideIndex = 0,
            TimeSeconds = 0.5f, PlaneRotationRadians = 1.5f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.LowerArm, SideIndex = 0,
            TimeSeconds = 1.0f, PlaneRotationRadians = 3.0f
        });

        var result = track.Evaluate(0f);

        Assert.That(result.PlaneRotationRadians, Is.EqualTo(1.5f));
    }

    [Test]
    public void Evaluate_AfterLastKeyframe_ReturnsLastValue()
    {
        var track = new AnimationTrack { PartType = BodyPartType.LowerArm, SideIndex = 0 };
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.LowerArm, SideIndex = 0,
            TimeSeconds = 0f, PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.LowerArm, SideIndex = 0,
            TimeSeconds = 0.5f, PlaneRotationRadians = 2.0f
        });

        var result = track.Evaluate(10f);

        Assert.That(result.PlaneRotationRadians, Is.EqualTo(2.0f));
    }

    [Test]
    public void AddKeyframe_MismatchedPartType_Throws()
    {
        var track = new AnimationTrack { PartType = BodyPartType.UpperArm, SideIndex = 0 };

        Assert.Throws<ArgumentException>(() => track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Hand, SideIndex = 0,
            TimeSeconds = 0f, PlaneRotationRadians = 0f
        }));
    }

    [Test]
    public void Evaluate_UnsortedKeyframes_SortsAndInterpolatesCorrectly()
    {
        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = 0 };
        // Add out of order
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = 0,
            TimeSeconds = 1f, PlaneRotationRadians = 4f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = 0,
            TimeSeconds = 0f, PlaneRotationRadians = 0f
        });

        var mid = track.Evaluate(0.25f);

        Assert.That(mid.PlaneRotationRadians, Is.EqualTo(1f).Within(0.001f));
    }
}

[TestFixture]
public class AnimationPoseTests
{
    [Test]
    public void SetAndGet_ReturnsCorrectValues()
    {
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 1.5f, 2f, 3f);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, 0, out var p), Is.True);
        Assert.That(p.RotationRadians, Is.EqualTo(1.5f));
        Assert.That(p.OffsetX, Is.EqualTo(2f));
        Assert.That(p.OffsetY, Is.EqualTo(3f));
    }

    [Test]
    public void TryGetPartPose_MissingPart_ReturnsFalse()
    {
        var pose = new AnimationPose();

        Assert.That(pose.TryGetPartPose(BodyPartType.Head, 0, out _), Is.False);
    }

    [Test]
    public void Blend_WeightZero_ReturnsThisPose()
    {
        var a = new AnimationPose();
        a.SetPartPose(BodyPartType.UpperArm, 0, 2f);

        var b = new AnimationPose();
        b.SetPartPose(BodyPartType.UpperArm, 0, 8f);

        var blended = a.Blend(b, 0f);

        Assert.That(blended.TryGetPartPose(BodyPartType.UpperArm, 0, out var p), Is.True);
        Assert.That(p.RotationRadians, Is.EqualTo(2f).Within(0.001f));
    }

    [Test]
    public void Blend_WeightOne_ReturnsOtherPose()
    {
        var a = new AnimationPose();
        a.SetPartPose(BodyPartType.UpperArm, 0, 2f);

        var b = new AnimationPose();
        b.SetPartPose(BodyPartType.UpperArm, 0, 8f);

        var blended = a.Blend(b, 1f);

        Assert.That(blended.TryGetPartPose(BodyPartType.UpperArm, 0, out var p), Is.True);
        Assert.That(p.RotationRadians, Is.EqualTo(8f).Within(0.001f));
    }

    [Test]
    public void Blend_WeightHalf_ReturnsMidpoint()
    {
        var a = new AnimationPose();
        a.SetPartPose(BodyPartType.Hand, 1, 0f, 0f, 0f);

        var b = new AnimationPose();
        b.SetPartPose(BodyPartType.Hand, 1, 4f, 10f, 20f);

        var blended = a.Blend(b, 0.5f);

        Assert.That(blended.TryGetPartPose(BodyPartType.Hand, 1, out var p), Is.True);
        Assert.That(p.RotationRadians, Is.EqualTo(2f).Within(0.001f));
        Assert.That(p.OffsetX, Is.EqualTo(5f).Within(0.001f));
        Assert.That(p.OffsetY, Is.EqualTo(10f).Within(0.001f));
    }

    [Test]
    public void Blend_DisjointParts_BlendsTowardsZero()
    {
        var a = new AnimationPose();
        a.SetPartPose(BodyPartType.UpperArm, 0, 4f);

        var b = new AnimationPose();
        b.SetPartPose(BodyPartType.LowerArm, 0, 6f);

        var blended = a.Blend(b, 0.5f);

        // UpperArm only in A: blended towards zero
        Assert.That(blended.TryGetPartPose(BodyPartType.UpperArm, 0, out var armPose), Is.True);
        Assert.That(armPose.RotationRadians, Is.EqualTo(2f).Within(0.001f));

        // LowerArm only in B: blended from zero
        Assert.That(blended.TryGetPartPose(BodyPartType.LowerArm, 0, out var lowerPose), Is.True);
        Assert.That(lowerPose.RotationRadians, Is.EqualTo(3f).Within(0.001f));
    }
}

[TestFixture]
public class JointConstraintTests
{
    [Test]
    public void Clamp_WithinRange_ReturnsUnchanged()
    {
        var constraint = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -1f,
            MaxRotationRadians = 1f
        };

        Assert.That(constraint.Clamp(0.5f), Is.EqualTo(0.5f));
    }

    [Test]
    public void Clamp_BelowMin_ReturnsMin()
    {
        var constraint = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -1f,
            MaxRotationRadians = 1f
        };

        Assert.That(constraint.Clamp(-5f), Is.EqualTo(-1f));
    }

    [Test]
    public void Clamp_AboveMax_ReturnsMax()
    {
        var constraint = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -1f,
            MaxRotationRadians = 1f
        };

        Assert.That(constraint.Clamp(5f), Is.EqualTo(1f));
    }

    [Test]
    public void Clamp_AtBoundary_ReturnsBoundaryValue()
    {
        var constraint = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -1f,
            MaxRotationRadians = 1f
        };

        Assert.That(constraint.Clamp(-1f), Is.EqualTo(-1f));
        Assert.That(constraint.Clamp(1f), Is.EqualTo(1f));
    }

    [Test]
    public void HumanoidDefaults_ContainsExpectedPartTypes()
    {
        var defaults = JointConstraint.HumanoidDefaults;

        Assert.That(defaults.ContainsKey(BodyPartType.Head), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.UpperArm), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.LowerArm), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.Hand), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.Finger), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.UpperLeg), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.LowerLeg), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.Foot), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.Toe), Is.True);
        Assert.That(defaults.ContainsKey(BodyPartType.Tail), Is.True);
    }

    [Test]
    public void HumanoidDefaults_ElbowLocksIndependentPlanarRotation()
    {
        var elbow = JointConstraint.HumanoidDefaults[BodyPartType.LowerArm];

        // The existing arm-chain projection drives elbow flexion; independent planar rotation is locked.
        Assert.That(elbow.JointType, Is.EqualTo(JointType.Hinge));
        Assert.That(elbow.MinRotationRadians, Is.Zero);
        Assert.That(elbow.MaxRotationRadians, Is.Zero);
        Assert.That(elbow.Clamp(-1f), Is.Zero);
        Assert.That(elbow.Clamp(2.5f), Is.Zero);
    }

    [Test]
    public void DefaultConstraint_UnconstrainedClamp_PassesThrough()
    {
        var unconstrained = new JointConstraint
        {
            JointType = JointType.BallSocket
            // Defaults: MinRotationRadians = float.MinValue, MaxRotationRadians = float.MaxValue
        };

        Assert.That(unconstrained.Clamp(100f), Is.EqualTo(100f));
        Assert.That(unconstrained.Clamp(-100f), Is.EqualTo(-100f));
    }
}

[TestFixture]
public class BodyPartMaskTests
{
    [Test]
    public void UpperBody_Default_IncludesTwoArmSets()
    {
        var mask = BodyPartMask.UpperBody();

        Assert.That(mask.Contains(BodyPartType.Head, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.Torso, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.UpperArm, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.UpperArm, 1), Is.True);
        Assert.That(mask.Contains(BodyPartType.Hand, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.Hand, 1), Is.True);
    }

    [Test]
    public void UpperBody_Default_ExcludesLegs()
    {
        var mask = BodyPartMask.UpperBody();

        Assert.That(mask.Contains(BodyPartType.UpperLeg, 0), Is.False);
        Assert.That(mask.Contains(BodyPartType.Foot, 0), Is.False);
    }

    [Test]
    public void UpperBody_FourArms_IncludesAllFourArmSideIndexes()
    {
        var mask = BodyPartMask.UpperBody(4);

        for (int side = 0; side < 4; side++)
        {
            Assert.That(mask.Contains(BodyPartType.UpperArm, side), Is.True,
                $"UpperArm side {side} should be included");
            Assert.That(mask.Contains(BodyPartType.LowerArm, side), Is.True,
                $"LowerArm side {side} should be included");
            Assert.That(mask.Contains(BodyPartType.Hand, side), Is.True,
                $"Hand side {side} should be included");
            Assert.That(mask.Contains(BodyPartType.Finger, side), Is.True,
                $"Finger side {side} should be included");
        }
    }

    [Test]
    public void UpperBody_FourArms_ExcludesSideIndexBeyondCount()
    {
        var mask = BodyPartMask.UpperBody(4);

        Assert.That(mask.Contains(BodyPartType.UpperArm, 4), Is.False);
        Assert.That(mask.Contains(BodyPartType.Hand, 5), Is.False);
    }

    [Test]
    public void UpperBody_ZeroArms_OnlyIncludesHeadAndTorso()
    {
        var mask = BodyPartMask.UpperBody(0);

        Assert.That(mask.Contains(BodyPartType.Head, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.Torso, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.UpperArm, 0), Is.False);
    }

    [Test]
    public void LowerBody_IncludesLegsAndTail()
    {
        var mask = BodyPartMask.LowerBody();

        Assert.That(mask.Contains(BodyPartType.UpperLeg, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.UpperLeg, 1), Is.True);
        Assert.That(mask.Contains(BodyPartType.Foot, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.Tail, 0), Is.True);
    }

    [Test]
    public void LegChain_IncludesOneSideLegFootToeOnly()
    {
        var mask = BodyPartMask.LegChain(1);

        Assert.That(mask.Contains(BodyPartType.UpperLeg, 1), Is.True);
        Assert.That(mask.Contains(BodyPartType.LowerLeg, 1), Is.True);
        Assert.That(mask.Contains(BodyPartType.Foot, 1), Is.True);
        Assert.That(mask.Contains(BodyPartType.Toe, 1), Is.True);

        Assert.That(mask.Contains(BodyPartType.UpperLeg, 0), Is.False);
        Assert.That(mask.Contains(BodyPartType.Tail, 0), Is.False);
    }

    [Test]
    public void AllParts_IsUnionOfUpperAndLower()
    {
        var all = BodyPartMask.AllParts();
        var upper = BodyPartMask.UpperBody();
        var lower = BodyPartMask.LowerBody();

        foreach (var part in upper.IncludedParts)
            Assert.That(all.Contains(part.PartType, part.SideIndex), Is.True,
                $"{part.PartType} side {part.SideIndex} from UpperBody should be in AllParts");

        foreach (var part in lower.IncludedParts)
            Assert.That(all.Contains(part.PartType, part.SideIndex), Is.True,
                $"{part.PartType} side {part.SideIndex} from LowerBody should be in AllParts");
    }

    [Test]
    public void IncludeExclude_WorksCorrectly()
    {
        var mask = new BodyPartMask();
        mask.Include(BodyPartType.Head, 0);

        Assert.That(mask.Contains(BodyPartType.Head, 0), Is.True);

        mask.Exclude(BodyPartType.Head, 0);

        Assert.That(mask.Contains(BodyPartType.Head, 0), Is.False);
    }
}
