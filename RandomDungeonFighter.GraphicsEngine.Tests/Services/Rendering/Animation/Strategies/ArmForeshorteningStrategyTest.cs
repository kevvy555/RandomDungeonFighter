using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.Strategies;

[TestFixture]
public sealed class ArmForeshorteningStrategyTest
{
    private const float Tol = 1e-4f;
    private static readonly ArmForeshorteningStrategy Strategy = new();

    private static BodyPartComponent DummyPart(BodyPartType type, int sideIndex, float w = 0.2f, float h = 0.5f) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, w, h, 0.15) { SideIndex = sideIndex };

    private static LimbLayoutEntry Entry(BodyPartType type, int side, Vector2 rest, Vector2 norm)
    {
        return new LimbLayoutEntry
        {
            Part = DummyPart(type, side),
            RestOffset = rest,
            NormSize = norm,
            SideIndex = side,
            ParentPartType = BodyPartType.Torso,
        };
    }

    private static void AssertVec2(Vector2 expected, Vector2 actual)
    {
        Assert.That(actual.X, Is.EqualTo(expected.X).Within(Tol));
        Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(Tol));
    }

    private static Vector2 Rot2(Vector2 v, float angleRad)
    {
        float c = MathF.Cos(angleRad);
        float s = MathF.Sin(angleRad);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    /// <summary>
    /// The hand's distal edge (knuckle row) and the finger's attachment edge (pivot toward the hand) use the same
    /// pivot convention as <see cref="CreatureBodyLayout"/>: parent joint is local −Y/2 from the part centre, so the
    /// palm row is local +Y/2 from the hand centre. The finger knuckle must not sit on the wrist side of that plane.
    /// </summary>
    private static void AssertFingerKnuckleReachesHandDistalPlane(
        float uaAnimPitch,
        float uaAnimRotation,
        Vector2 restFingerMinusHand,
        float[] wristTwistsRad,
        float handNormH = 0.22f,
        float fingerNormH = 0.09f)
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var laKey = (BodyPartType.LowerArm, side);
        var handKey = (BodyPartType.Hand, side);
        var fingerKey = (BodyPartType.Finger, 0);

        var handRest = new Vector2(0.02f, 2.04f);
        var handNorm = new Vector2(0.16f, handNormH);
        var fingerNorm = new Vector2(0.05f, fingerNormH);

        foreach (float wrist in wristTwistsRad)
        {
            var fingerRest = handRest + restFingerMinusHand;
            var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
            {
                [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, uaAnimRotation, uaAnimPitch),
                [laKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
                [handKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, uaAnimRotation + wrist, 0f),
                [fingerKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
            };
            var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
            {
                [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
                [laKey] = Entry(BodyPartType.LowerArm, side, new Vector2(0f, 1.55f), new Vector2(0.18f, 0.45f)),
                [handKey] = Entry(BodyPartType.Hand, side, handRest, handNorm),
                [fingerKey] = Entry(BodyPartType.Finger, 0, fingerRest, fingerNorm),
            };

            Strategy.PostProcess(result, lookup);

            var handPose = result[handKey];
            var fingerPose = result[fingerKey];
            float drawRot = handPose.AnimRotation;
            Assert.That(fingerPose.AnimRotation, Is.EqualTo(drawRot).Within(Tol));

            Vector2 handC = handRest + handPose.AnimOffset;
            Vector2 fingerC = fingerRest + fingerPose.AnimOffset;

            // Expected ray from hand toward this finger (same rotation the strategy applies to the rest offset).
            Vector2 restDelta = fingerRest - handRest;
            float restLen = restDelta.Length();
            Assert.That(restLen, Is.GreaterThan(1e-5f));
            Vector2 intendedHandToFinger = Rot2(restDelta, drawRot);
            Vector2 towardFinger = intendedHandToFinger / restLen;

            Vector2 actualHandToFinger = fingerC - handC;
            Assert.That(actualHandToFinger.LengthSquared(), Is.GreaterThan(1e-10f));
            Assert.That(
                Vector2.Dot(actualHandToFinger, intendedHandToFinger),
                Is.GreaterThan(0f),
                "Finger centre must lie on the distal side of the hand along the intended layout ray (not flipped toward the wrist).");

            // Texture +Y = toward fingertips at rest; rotated with the hand for the palm / distal cap.
            Vector2 distalUnit = Rot2(new Vector2(0f, 1f), drawRot);
            float handHalfH = handNorm.Y * 0.5f;
            float fingerHalfH = fingerNorm.Y * 0.5f;

            // How far the hand's distal half extends along the actual finger ray (handles wrist twist).
            float handFrontAlong = handHalfH * MathF.Abs(Vector2.Dot(distalUnit, towardFinger));

            // Knuckle = finger centre + pivot toward parent (local −Y/2), same as CreatureBodyLayout.
            Vector2 fingerKnuckleBack = fingerC + Rot2(new Vector2(0f, -fingerHalfH), drawRot);

            float knuckleAlong = Vector2.Dot(fingerKnuckleBack - handC, towardFinger);

            Assert.That(handFrontAlong, Is.GreaterThan(1e-4f));
            Assert.That(
                knuckleAlong,
                Is.GreaterThanOrEqualTo(handFrontAlong - 0.05f),
                $"Finger pivot (knuckle) must sit at least near the hand's distal cap along the finger ray, not on the wrist side. wrist={wrist}, uaRot={uaAnimRotation}, uaPitch={uaAnimPitch}");
        }
    }

    [Test]
    public void PostProcess_FingerKnuckleDistalOfHandFront_NegativeElevation_VariousWrists() =>
        AssertFingerKnuckleReachesHandDistalPlane(
            -MathF.PI / 2f,
            0f,
            restFingerMinusHand: new Vector2(-0.1f, 0.06f),
            wristTwistsRad: [-1.2f, 0f, 1.2f]);

    [Test]
    public void PostProcess_EmptyResult_DoesNotThrow()
    {
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>();
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();
        Assert.DoesNotThrow(() => Strategy.PostProcess(result, lookup));
    }

    [Test]
    public void PostProcess_NoUpperArm_LeavesEntriesUnchanged()
    {
        var key = (BodyPartType.Torso, 0);
        var before = new JointPoseApplier.AppliedPose(new Vector2(3f, 4f), 0.7f, 0.2f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> { [key] = before };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();

        Strategy.PostProcess(result, lookup);

        Assert.That(result[key], Is.EqualTo(before));
    }

    [Test]
    public void PostProcess_UpperArmMissingEntryLookup_SkipsThatArm()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var before = new JointPoseApplier.AppliedPose(Vector2.One, 0f, MathF.PI / 2f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> { [uaKey] = before };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();

        Strategy.PostProcess(result, lookup);

        Assert.That(result[uaKey], Is.EqualTo(before));
    }

    [Test]
    public void PostProcess_UpperArmOnly_HorizontalElevation_ReprojectsOffsetAndPitch()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var uaRest = new Vector2(0f, 1f);
        var uaNorm = new Vector2(0.2f, 0.5f);
        float elevation = MathF.PI / 2f;

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, elevation),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, uaRest, uaNorm),
        };

        Strategy.PostProcess(result, lookup);

        var pose = result[uaKey];
        AssertVec2(new Vector2(0f, -0.5f), pose.AnimOffset);
        Assert.That(pose.AnimRotation, Is.EqualTo(0f).Within(Tol));
        Assert.That(pose.AnimPitch, Is.EqualTo(0f).Within(Tol));
        Assert.That(pose.IsBackFacing, Is.False);
    }

    [Test]
    public void PostProcess_NegativeElevation_SetsBackFacingAndMirrorsDepthAlongChain()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        float elevation = -MathF.PI / 4f;

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, elevation),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
        };

        Strategy.PostProcess(result, lookup);

        var forward = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.Abs(elevation)),
        };
        var lookup2 = new Dictionary<(BodyPartType, int), LimbLayoutEntry>(lookup);
        Strategy.PostProcess(forward, lookup2);

        Assert.That(result[uaKey].IsBackFacing, Is.True);
        Assert.That(forward[uaKey].IsBackFacing, Is.False);
        Assert.That(result[uaKey].AnimOffset.Y, Is.GreaterThan(forward[uaKey].AnimOffset.Y));
    }

    [Test]
    public void PostProcess_ElevationBeyondPi_ClampsToPi()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 9f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
        };

        Strategy.PostProcess(result, lookup);

        // Same outcome as AnimPitch == PI (collapsed): projScale 0, large foreshortPitch.
        var clamped = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI),
        };
        var lookup2 = new Dictionary<(BodyPartType, int), LimbLayoutEntry>(lookup);
        Strategy.PostProcess(clamped, lookup2);

        AssertVec2(clamped[uaKey].AnimOffset, result[uaKey].AnimOffset);
        Assert.That(result[uaKey].AnimPitch, Is.EqualTo(clamped[uaKey].AnimPitch).Within(Tol));
    }

    [Test]
    public void PostProcess_ChainPartMissingFromResult_IsSkippedOtherPartsStillUpdated()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var handKey = (BodyPartType.Hand, side);

        var uaBefore = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f);
        var handBefore = new JointPoseApplier.AppliedPose(Vector2.Zero, 0.9f, 0f);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = uaBefore,
            [handKey] = handBefore,
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [handKey] = Entry(BodyPartType.Hand, side, new Vector2(0f, 2f), new Vector2(0.15f, 0.2f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[uaKey].AnimOffset, Is.Not.EqualTo(uaBefore.AnimOffset));
        Assert.That(result[handKey].AnimOffset, Is.Not.EqualTo(handBefore.AnimOffset));
        Assert.That(result[handKey].AnimRotation, Is.EqualTo(0.9f).Within(Tol));
    }

    [Test]
    public void PostProcess_ChainPartMissingFromLookup_IsSkipped()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var laKey = (BodyPartType.LowerArm, side);

        var laBefore = new JointPoseApplier.AppliedPose(new Vector2(0.5f, 0.5f), 0f, 0f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [laKey] = laBefore,
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[laKey], Is.EqualTo(laBefore));
    }

    [Test]
    public void PostProcess_Shoulder_UpdatesPitchOnlyAndCapsAtMaxShoulderPitch()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var shKey = (BodyPartType.Shoulder, side);

        var shBefore = new JointPoseApplier.AppliedPose(new Vector2(0.1f, 0.2f), 0.3f, 0f, AnimYaw: 0.05f);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 1.2f),
            [shKey] = shBefore,
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [shKey] = Entry(BodyPartType.Shoulder, side, new Vector2(0f, 0.8f), new Vector2(0.15f, 0.12f)),
        };

        Strategy.PostProcess(result, lookup);

        var sh = result[shKey];
        AssertVec2(shBefore.AnimOffset, sh.AnimOffset);
        Assert.That(sh.AnimRotation, Is.EqualTo(shBefore.AnimRotation).Within(Tol));
        Assert.That(sh.AnimPitch, Is.EqualTo(0.6435f).Within(1e-3f));
        Assert.That(sh.IsBackFacing, Is.False);
    }

    [Test]
    public void PostProcess_FingerUsesHandWorldRotation_AndMatchingSideParityOnly()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var handKey = (BodyPartType.Hand, side);
        var fEven = (BodyPartType.Finger, 0);
        var fOdd = (BodyPartType.Finger, 1);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [handKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0.55f, 0f),
            [fEven] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0.02f),
            [fOdd] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0.03f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [handKey] = Entry(BodyPartType.Hand, side, new Vector2(0f, 2f), new Vector2(0.15f, 0.2f)),
            [fEven] = Entry(BodyPartType.Finger, 0, new Vector2(-0.05f, 2.15f), new Vector2(0.04f, 0.08f)),
            [fOdd] = Entry(BodyPartType.Finger, 1, new Vector2(0.05f, 2.15f), new Vector2(0.04f, 0.08f)),
        };

        var oddBefore = result[fOdd];

        Strategy.PostProcess(result, lookup);

        Assert.That(result[fEven].AnimRotation, Is.EqualTo(0.55f).Within(Tol));
        Assert.That(result[fOdd], Is.EqualTo(oddBefore));
    }

    [Test]
    public void PostProcess_HandMissing_FingerRotationFallsBackToDefaultStructZero()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var fKey = (BodyPartType.Finger, 0);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [fKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0.99f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [fKey] = Entry(BodyPartType.Finger, 0, new Vector2(0f, 2f), new Vector2(0.04f, 0.08f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[fKey].AnimRotation, Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void PostProcess_TwoUpperArmsOnDifferentSides_ProcessedIndependently()
    {
        var uaLeft = (BodyPartType.UpperArm, 0);
        var uaRight = (BodyPartType.UpperArm, 1);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaLeft] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [uaRight] = new JointPoseApplier.AppliedPose(Vector2.Zero, MathF.PI / 2f, MathF.PI / 2f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaLeft] = Entry(BodyPartType.UpperArm, 0, new Vector2(-0.5f, 1f), new Vector2(0.2f, 0.5f)),
            [uaRight] = Entry(BodyPartType.UpperArm, 1, new Vector2(0.5f, 1f), new Vector2(0.2f, 0.5f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[uaLeft].AnimPitch, Is.EqualTo(0f).Within(Tol));
        Assert.That(result[uaRight].AnimPitch, Is.EqualTo(0f).Within(Tol));
        Assert.That(result[uaLeft].AnimOffset, Is.Not.EqualTo(result[uaRight].AnimOffset));
    }

    [Test]
    public void PostProcess_ElevationBelowNegativePi_ClampsToNegativePi()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, -9f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
        };

        Strategy.PostProcess(result, lookup);

        var clamped = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, -MathF.PI),
        };
        var lookup2 = new Dictionary<(BodyPartType, int), LimbLayoutEntry>(lookup);
        Strategy.PostProcess(clamped, lookup2);

        AssertVec2(clamped[uaKey].AnimOffset, result[uaKey].AnimOffset);
        Assert.That(result[uaKey].AnimPitch, Is.EqualTo(clamped[uaKey].AnimPitch).Within(Tol));
    }

    [Test]
    public void PostProcess_ElevationZero_CollapsedAlongChain_NotBackFacing()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var uaRest = new Vector2(0f, 1f);
        var uaNorm = new Vector2(0.2f, 0.5f);
        var shoulderY = uaRest.Y - uaNorm.Y * 0.5f;

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, uaRest, uaNorm),
        };

        Strategy.PostProcess(result, lookup);

        var pose = result[uaKey];
        Assert.That(pose.IsBackFacing, Is.False);
        Assert.That(pose.AnimPitch, Is.EqualTo(MathF.PI / 2f).Within(Tol));
        var expectedOffset = new Vector2(0f, shoulderY - uaRest.Y);
        AssertVec2(expectedOffset, pose.AnimOffset);
    }

    [Test]
    public void PostProcess_NonZeroUpperArmRotation_ChangesProjectedOffsetsAlongChainDir()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var laKey = (BodyPartType.LowerArm, side);
        float rot = MathF.PI / 4f;
        float elevation = MathF.PI / 2f;

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, rot, elevation),
            [laKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [laKey] = Entry(BodyPartType.LowerArm, side, new Vector2(0f, 1.55f), new Vector2(0.18f, 0.45f)),
        };

        Strategy.PostProcess(result, lookup);

        var resultZeroRot = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, elevation),
            [laKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
        };
        var lookup2 = new Dictionary<(BodyPartType, int), LimbLayoutEntry>(lookup);
        Strategy.PostProcess(resultZeroRot, lookup2);

        Assert.That(result[laKey].AnimOffset, Is.Not.EqualTo(resultZeroRot[laKey].AnimOffset));
        Assert.That(result[uaKey].AnimOffset, Is.Not.EqualTo(resultZeroRot[uaKey].AnimOffset));
    }

    [Test]
    public void PostProcess_LowerArmLocalPitch_ChangesFinalPitchAndOffsetVersusZeroLocalPitch()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var laKey = (BodyPartType.LowerArm, side);

        var withLocal = BuildFullChain(side, lowerArmLocalPitch: 0.45f);
        var withoutLocal = BuildFullChain(side, lowerArmLocalPitch: 0f);

        Strategy.PostProcess(withLocal.Result, withLocal.Lookup);
        Strategy.PostProcess(withoutLocal.Result, withoutLocal.Lookup);

        Assert.That(withLocal.Result[laKey].AnimPitch, Is.GreaterThan(withoutLocal.Result[laKey].AnimPitch));
        Assert.That(withLocal.Result[laKey].AnimOffset, Is.Not.EqualTo(withoutLocal.Result[laKey].AnimOffset));
    }

    [Test]
    public void PostProcess_HandLocalPitch_ChangesHandOffsetVersusZeroLocalPitch()
    {
        int side = 0;
        var handKey = (BodyPartType.Hand, side);

        var withLocal = BuildFullChain(side, handLocalPitch: 0.35f);
        var withoutLocal = BuildFullChain(side, handLocalPitch: 0f);

        Strategy.PostProcess(withLocal.Result, withLocal.Lookup);
        Strategy.PostProcess(withoutLocal.Result, withoutLocal.Lookup);

        Assert.That(withLocal.Result[handKey].AnimPitch, Is.GreaterThan(withoutLocal.Result[handKey].AnimPitch));
        Assert.That(withLocal.Result[handKey].AnimOffset, Is.Not.EqualTo(withoutLocal.Result[handKey].AnimOffset));
    }

    [Test]
    public void PostProcess_CumulativeChainShift_HandOffsetDependsOnLowerArmLocalPitch()
    {
        int side = 0;
        var handKey = (BodyPartType.Hand, side);

        var laPitch = BuildFullChain(side, lowerArmLocalPitch: 0.5f, handLocalPitch: 0f);
        var noLaPitch = BuildFullChain(side, lowerArmLocalPitch: 0f, handLocalPitch: 0f);

        Strategy.PostProcess(laPitch.Result, laPitch.Lookup);
        Strategy.PostProcess(noLaPitch.Result, noLaPitch.Lookup);

        Assert.That(laPitch.Result[handKey].AnimOffset, Is.Not.EqualTo(noLaPitch.Result[handKey].AnimOffset));
    }

    [Test]
    public void PostProcess_UpperArmOnlyHorizontal_NoExtraShrinkage_TotalShiftBranchDoesNotChangeUaOffset()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        float elevation = MathF.PI / 2f;
        var uaRest = new Vector2(0f, 1f);
        var uaNorm = new Vector2(0.2f, 0.5f);
        var shoulder = uaRest - new Vector2(0f, uaNorm.Y * 0.5f);
        float rot = 0f;
        var chainDir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));
        float depthSign = 1f;
        float projScale = MathF.Abs(MathF.Sin(elevation));
        float yDist = uaRest.Y - shoulder.Y;
        float lateral = 0f;
        var perpDir = new Vector2(MathF.Cos(rot), MathF.Sin(rot));
        var projected = shoulder + chainDir * (yDist * projScale * depthSign) + perpDir * lateral;
        var expectedOffset = projected - uaRest;

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, rot, elevation),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, uaRest, uaNorm),
        };

        Strategy.PostProcess(result, lookup);

        AssertVec2(expectedOffset, result[uaKey].AnimOffset);
    }

    [Test]
    public void PostProcess_FingerMissingFromLookup_IsSkipped()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var handKey = (BodyPartType.Hand, side);
        var fKey = (BodyPartType.Finger, 0);

        var fBefore = new JointPoseApplier.AppliedPose(new Vector2(0.02f, 0.03f), 0.1f, 0.05f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [handKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0.2f, 0f),
            [fKey] = fBefore,
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [handKey] = Entry(BodyPartType.Hand, side, new Vector2(0f, 2f), new Vector2(0.15f, 0.2f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[fKey], Is.EqualTo(fBefore));
    }

    [Test]
    public void PostProcess_FingerLocalPitch_ChangesFinalFingerPitchAndOffset()
    {
        int side = 0;
        var fKey = (BodyPartType.Finger, 0);

        var hi = BuildFullChain(side, fingerLocalPitch: 0.55f);
        var lo = BuildFullChain(side, fingerLocalPitch: 0f);

        Strategy.PostProcess(hi.Result, hi.Lookup);
        Strategy.PostProcess(lo.Result, lo.Lookup);

        Assert.That(hi.Result[fKey].AnimPitch, Is.GreaterThan(lo.Result[fKey].AnimPitch));
        Assert.That(hi.Result[fKey].AnimOffset, Is.Not.EqualTo(lo.Result[fKey].AnimOffset));
    }

    [Test]
    public void PostProcess_NoShoulderKey_DoesNotThrow_AndDoesNotAddShoulder()
    {
        int side = 0;
        var chain = BuildFullChain(side);
        Assert.That(chain.Result.ContainsKey((BodyPartType.Shoulder, side)), Is.False);

        Assert.DoesNotThrow(() => Strategy.PostProcess(chain.Result, chain.Lookup));
        Assert.That(chain.Result.ContainsKey((BodyPartType.Shoulder, side)), Is.False);
    }

    [Test]
    public void PostProcess_ShoulderNegativeElevation_IsBackFacingAndCapsPitch()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var shKey = (BodyPartType.Shoulder, side);

        var shBefore = new JointPoseApplier.AppliedPose(new Vector2(0.11f, 0.22f), 0.4f, 0f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, -1.15f),
            [shKey] = shBefore,
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [shKey] = Entry(BodyPartType.Shoulder, side, new Vector2(0f, 0.8f), new Vector2(0.15f, 0.12f)),
        };

        Strategy.PostProcess(result, lookup);

        var sh = result[shKey];
        Assert.That(sh.IsBackFacing, Is.True);
        Assert.That(sh.AnimPitch, Is.EqualTo(0.6435f).Within(1e-3f));
        AssertVec2(shBefore.AnimOffset, sh.AnimOffset);
    }

    [Test]
    public void PostProcess_RightUpperArm_ProcessesOddFingerIndicesOnly()
    {
        int side = 1;
        var uaKey = (BodyPartType.UpperArm, side);
        var handKey = (BodyPartType.Hand, side);
        var fOdd = (BodyPartType.Finger, 1);
        var fEven = (BodyPartType.Finger, 0);

        var oddBefore = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0.01f);
        var evenBefore = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0.02f);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [handKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0.66f, 0f),
            [fOdd] = oddBefore,
            [fEven] = evenBefore,
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0.55f, 1f), new Vector2(0.2f, 0.5f)),
            [handKey] = Entry(BodyPartType.Hand, side, new Vector2(0.55f, 2f), new Vector2(0.15f, 0.2f)),
            [fOdd] = Entry(BodyPartType.Finger, 1, new Vector2(0.5f, 2.12f), new Vector2(0.04f, 0.08f)),
            [fEven] = Entry(BodyPartType.Finger, 0, new Vector2(0.45f, 2.12f), new Vector2(0.04f, 0.08f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[fOdd].AnimRotation, Is.EqualTo(0.66f).Within(Tol));
        Assert.That(result[fEven], Is.EqualTo(evenBefore));
    }

    [Test]
    public void PostProcess_TwoEvenFingersSameSide_BothReceiveHandRotation()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var handKey = (BodyPartType.Hand, side);
        var f0 = (BodyPartType.Finger, 0);
        var f2 = (BodyPartType.Finger, 2);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [handKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0.42f, 0f),
            [f0] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
            [f2] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [handKey] = Entry(BodyPartType.Hand, side, new Vector2(0f, 2f), new Vector2(0.15f, 0.2f)),
            [f0] = Entry(BodyPartType.Finger, 0, new Vector2(-0.06f, 2.14f), new Vector2(0.04f, 0.08f)),
            [f2] = Entry(BodyPartType.Finger, 2, new Vector2(0.06f, 2.14f), new Vector2(0.04f, 0.08f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[f0].AnimRotation, Is.EqualTo(0.42f).Within(Tol));
        Assert.That(result[f2].AnimRotation, Is.EqualTo(0.42f).Within(Tol));
    }

    [Test]
    public void PostProcess_HandHugeLocalPitch_UsesCosineFloorInShrinkage()
    {
        int side = 0;
        var uaKey = (BodyPartType.UpperArm, side);
        var handKey = (BodyPartType.Hand, side);
        var laKey = (BodyPartType.LowerArm, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [laKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
            [handKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 2.8f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [laKey] = Entry(BodyPartType.LowerArm, side, new Vector2(0f, 1.55f), new Vector2(0.18f, 0.45f)),
            [handKey] = Entry(BodyPartType.Hand, side, new Vector2(0f, 2.1f), new Vector2(0.15f, 0.22f)),
        };

        var mild = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [laKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
            [handKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0.05f),
        };
        var lookup2 = new Dictionary<(BodyPartType, int), LimbLayoutEntry>(lookup);

        Strategy.PostProcess(result, lookup);
        Strategy.PostProcess(mild, lookup2);

        Assert.That(result[handKey].AnimOffset, Is.Not.EqualTo(mild[handKey].AnimOffset));
        Assert.That(result[handKey].AnimPitch, Is.GreaterThan(mild[handKey].AnimPitch));
    }

    private static (Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> Result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> Lookup) BuildFullChain(
        int side,
        float lowerArmLocalPitch = 0f,
        float handLocalPitch = 0f,
        float fingerLocalPitch = 0f)
    {
        var uaKey = (BodyPartType.UpperArm, side);
        var laKey = (BodyPartType.LowerArm, side);
        var handKey = (BodyPartType.Hand, side);
        var fKey = (BodyPartType.Finger, side * 2);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [laKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, lowerArmLocalPitch),
            [handKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0.3f, handLocalPitch),
            [fKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, fingerLocalPitch),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey] = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f), new Vector2(0.2f, 0.5f)),
            [laKey] = Entry(BodyPartType.LowerArm, side, new Vector2(0f, 1.55f), new Vector2(0.18f, 0.45f)),
            [handKey] = Entry(BodyPartType.Hand, side, new Vector2(0f, 2f), new Vector2(0.15f, 0.2f)),
            [fKey] = Entry(BodyPartType.Finger, side * 2, new Vector2(-0.05f, 2.12f), new Vector2(0.04f, 0.08f)),
        };

        return (result, lookup);
    }

}
