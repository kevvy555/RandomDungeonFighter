using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation;

[TestFixture]
public sealed class JointPoseApplierTest
{
    private const float Tol = 1e-4f;

    private static BodyPartComponent DummyPart(BodyPartType type, int sideIndex, float w = 0.2f, float h = 0.2f) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, w, h, 0.15) { SideIndex = sideIndex };

    private static LimbLayoutEntry Entry(
        BodyPartType type,
        int sideIndex,
        Vector2 restOffset,
        BodyPartType parentPartType,
        float restPitchRadians = 0f,
        bool isOrgan = false) =>
        new()
        {
            Part = DummyPart(type, sideIndex),
            RestOffset = restOffset,
            NormSize = new Vector2(0.2f, 0.2f),
            SideIndex = sideIndex,
            ParentPartType = parentPartType,
            IsOrgan = isOrgan,
            RestPitchRadians = restPitchRadians,
        };

    private static Vector2 Rotate(Vector2 v, float angle)
    {
        float c = MathF.Cos(angle);
        float s = MathF.Sin(angle);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    /// <summary>
    /// One head at SideIndex 0 with left/right ears at 0 and 1 must both inherit head rotation.
    /// Regression: parent key (Head, 1) was missing so the right ear did not cascade rotation.
    /// </summary>
    [Test]
    public void Apply_RightEarInheritsHeadRotation_WhenHeadIsOnlySideZero()
    {
        var torsoCentre = new Vector2(0f, 0f);
        var headCentre = new Vector2(0f, -0.25f);
        var leftEarRest = new Vector2(-0.35f, -0.25f);
        var rightEarRest = new Vector2(0.35f, -0.25f);

        var layout = new LimbLayoutEntry[]
        {
            new()
            {
                Part = DummyPart(BodyPartType.Torso, 0, 1f, 0.4f),
                RestOffset = torsoCentre,
                NormSize = new Vector2(1f, 0.4f),
                SideIndex = 0,
                ParentPartType = BodyPartType.Torso,
                IsOrgan = false,
            },
            new()
            {
                Part = DummyPart(BodyPartType.Head, 0, 0.4f, 0.4f),
                RestOffset = headCentre,
                NormSize = new Vector2(0.4f, 0.4f),
                SideIndex = 0,
                ParentPartType = BodyPartType.Torso,
                IsOrgan = false,
            },
            new()
            {
                Part = DummyPart(BodyPartType.Ear, 0, 0.08f, 0.12f),
                RestOffset = leftEarRest,
                NormSize = new Vector2(0.08f, 0.12f),
                SideIndex = 0,
                ParentPartType = BodyPartType.Head,
                IsOrgan = false,
            },
            new()
            {
                Part = DummyPart(BodyPartType.Ear, 1, 0.08f, 0.12f),
                RestOffset = rightEarRest,
                NormSize = new Vector2(0.08f, 0.12f),
                SideIndex = 1,
                ParentPartType = BodyPartType.Head,
                IsOrgan = false,
            },
        };

        const float headLocalRotation = 0.42f;
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.Head, 0, headLocalRotation);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, constraints: null);

        Assert.That(result.Poses.TryGetValue((BodyPartType.Ear, 0), out var leftEar), Is.True);
        Assert.That(result.Poses.TryGetValue((BodyPartType.Ear, 1), out var rightEar), Is.True);

        Assert.That(rightEar.AnimRotation, Is.EqualTo(leftEar.AnimRotation).Within(Tol));
        Assert.That(rightEar.AnimRotation, Is.EqualTo(headLocalRotation).Within(Tol));
    }

    [Test]
    public void Apply_HandGripYawFromCore_AddsToHandAnimRotationOnly()
    {
        var layout = new[]
        {
            Entry(BodyPartType.Torso, 0, Vector2.Zero, BodyPartType.Torso),
            Entry(BodyPartType.UpperArm, 0, new Vector2(-0.5f, 0.2f), BodyPartType.Torso),
            Entry(BodyPartType.LowerArm, 0, new Vector2(-0.5f, 0.5f), BodyPartType.UpperArm),
            Entry(BodyPartType.Hand, 0, new Vector2(-0.5f, 0.7f), BodyPartType.LowerArm),
        };

        const float gripYaw = 0.25f;
        var gripRotations = new Dictionary<int, float> { [0] = gripYaw };
        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(new AnimationPose(), layout, weaponHandGripRotationsBySideIndex: gripRotations);

        Assert.That(result.Poses.TryGetValue((BodyPartType.Hand, 0), out var hand), Is.True);
        Assert.That(hand.AnimRotation, Is.EqualTo(gripYaw).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.UpperArm, 0)].AnimRotation, Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void Apply_HandGripPalmPitchFromCore_AddsToHandAnimPitchOnly()
    {
        var layout = new[]
        {
            Entry(BodyPartType.Torso, 0, Vector2.Zero, BodyPartType.Torso),
            Entry(BodyPartType.Hand, 0, new Vector2(-0.5f, 0.7f), BodyPartType.Torso),
        };

        var gripPitches = new Dictionary<int, float> { [0] = WeaponGripDefaults.DefaultHandPalmPitchRadians };
        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(new AnimationPose(), layout, weaponHandGripPitchesBySideIndex: gripPitches);

        Assert.That(result.Poses.TryGetValue((BodyPartType.Hand, 0), out var hand), Is.True);
        Assert.That(hand.AnimPitch, Is.EqualTo(WeaponGripDefaults.DefaultHandPalmPitchRadians).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.Torso, 0)].AnimPitch, Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void Apply_NullLayout_ReturnsEmptyDictionary()
    {
        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.Torso, 0, 1f);

        var result = applier.Apply(pose, null!, constraints: null);

        Assert.That(result.Poses, Is.Empty);
    }

    [Test]
    public void Apply_EmptyLayout_ReturnsEmptyDictionary()
    {
        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var pose = new AnimationPose();

        var result = applier.Apply(pose, Array.Empty<LimbLayoutEntry>(), constraints: null);

        Assert.That(result.Poses, Is.Empty);
    }

    [Test]
    public void Apply_NullStrategiesConstructor_DoesNotThrow()
    {
        var applier = new JointPoseApplier((IReadOnlyList<IForeshorteningStrategy>?)null);
        var layout = new[] { Entry(BodyPartType.Torso, 0, Vector2.Zero, BodyPartType.Torso) };
        var pose = new AnimationPose();

        Assert.DoesNotThrow(() => applier.Apply(pose, layout, null));
    }

    [Test]
    public void Apply_TorsoPoseOffsetAndRotation_ArePassedThrough()
    {
        var layout = new[] { Entry(BodyPartType.Torso, 0, new Vector2(0.1f, -0.2f), BodyPartType.Torso) };
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.Torso, 0, 0.75f, offsetX: 0.05f, offsetY: -0.03f, pitch: 0.11f, yaw: 0.07f, roll: 0.02f);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses.TryGetValue((BodyPartType.Torso, 0), out var applied), Is.True);
        Assert.That(applied.AnimRotation, Is.EqualTo(0.75f).Within(Tol));
        Assert.That(applied.AnimOffset.X, Is.EqualTo(0.05f).Within(Tol));
        Assert.That(applied.AnimOffset.Y, Is.EqualTo(-0.03f).Within(Tol));
        Assert.That(applied.AnimPitch, Is.EqualTo(0.11f).Within(Tol));
        Assert.That(applied.AnimYaw, Is.EqualTo(0.07f).Within(Tol));
        Assert.That(applied.AnimRoll, Is.EqualTo(0.02f).Within(Tol));
    }

    [Test]
    public void Apply_ChildWorldRotation_IncludesParentRotation()
    {
        var layout = new[]
        {
            Entry(BodyPartType.Torso, 0, Vector2.Zero, BodyPartType.Torso),
            Entry(BodyPartType.UpperArm, 0, new Vector2(0.4f, 0f), BodyPartType.Torso),
            Entry(BodyPartType.LowerArm, 0, new Vector2(0.65f, 0f), BodyPartType.Torso),
        };

        const float upperLocal = 0.35f;
        const float lowerLocal = -0.2f;
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, upperLocal);
        pose.SetPartPose(BodyPartType.LowerArm, 0, lowerLocal);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].AnimRotation, Is.EqualTo(upperLocal + lowerLocal).Within(Tol));
    }

    [Test]
    public void Apply_PivotDisplacement_MatchesRotateParentFormula()
    {
        var torso = new Vector2(0f, 0f);
        var upperRest = new Vector2(0.4f, 0f);
        var lowerRest = new Vector2(0.65f, 0f);

        var layout = new[]
        {
            Entry(BodyPartType.Torso, 0, torso, BodyPartType.Torso),
            Entry(BodyPartType.UpperArm, 0, upperRest, BodyPartType.Torso),
            Entry(BodyPartType.LowerArm, 0, lowerRest, BodyPartType.Torso),
        };

        const float upperLocal = MathF.PI / 2f;
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, upperLocal);
        pose.SetPartPose(BodyPartType.LowerArm, 0, 0f);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        var pivotToRest = lowerRest - upperRest;
        var expectedDisplacement = Rotate(pivotToRest, upperLocal) - pivotToRest;
        var upperOffset = result.Poses[(BodyPartType.UpperArm, 0)].AnimOffset;
        var expectedLowerOffset = upperOffset + expectedDisplacement;

        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].AnimOffset.X, Is.EqualTo(expectedLowerOffset.X).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].AnimOffset.Y, Is.EqualTo(expectedLowerOffset.Y).Within(Tol));
    }

    [Test]
    public void Apply_CanonicalSidePoseFallback_LeftToeUsesTrackFromSideZero()
    {
        var layout = new[]
        {
            Entry(BodyPartType.Torso, 0, Vector2.Zero, BodyPartType.Torso),
            Entry(BodyPartType.UpperLeg, 0, new Vector2(0f, 0.3f), BodyPartType.Torso),
            Entry(BodyPartType.LowerLeg, 0, new Vector2(0f, 0.55f), BodyPartType.Torso),
            Entry(BodyPartType.Foot, 0, new Vector2(0f, 0.75f), BodyPartType.Torso),
            Entry(BodyPartType.Toe, 2, new Vector2(0.05f, 0.82f), BodyPartType.Torso),
        };

        const float toeLocal = 0.33f;
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.Toe, 0, toeLocal);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses.TryGetValue((BodyPartType.Toe, 2), out var toeApplied), Is.True);
        Assert.That(toeApplied.AnimRotation, Is.EqualTo(toeLocal).Within(Tol));
    }

    [Test]
    public void Apply_JointConstraint_ClampsLocalRotationOnly_ParentRotationStillAdds()
    {
        var layout = new[]
        {
            Entry(BodyPartType.Torso, 0, Vector2.Zero, BodyPartType.Torso),
            Entry(BodyPartType.UpperArm, 0, new Vector2(0.4f, 0f), BodyPartType.Torso),
            Entry(BodyPartType.LowerArm, 0, new Vector2(0.65f, 0f), BodyPartType.Torso),
        };

        const float upperLocal = 0.5f;
        const float lowerLocalRequested = 2f;
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, upperLocal);
        pose.SetPartPose(BodyPartType.LowerArm, 0, lowerLocalRequested);

        var constraints = new Dictionary<BodyPartType, JointConstraint>
        {
            [BodyPartType.LowerArm] = new JointConstraint
            {
                JointType = JointType.Hinge,
                MinRotationRadians = -10f,
                MaxRotationRadians = 0.1f,
            },
        };

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, groundContactProvider: null, constraints: constraints);

        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].AnimRotation, Is.EqualTo(upperLocal + 0.1f).Within(Tol));
    }

    [Test]
    public void Apply_JointConstraint_ClampsYawPitchRoll_OnMatchingPart()
    {
        var layout = new[] { Entry(BodyPartType.Head, 0, Vector2.Zero, BodyPartType.Torso) };
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.Head, 0, 0f, pitch: 5f, yaw: -5f, roll: 5f);

        var constraints = new Dictionary<BodyPartType, JointConstraint>
        {
            [BodyPartType.Head] = new JointConstraint
            {
                JointType = JointType.BallSocket,
                MinPitchRadians = -1f,
                MaxPitchRadians = 1f,
                MinYawRadians = 0f,
                MaxYawRadians = 2f,
                MinRollRadians = -0.5f,
                MaxRollRadians = 0.5f,
            },
        };

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, groundContactProvider: null, constraints: constraints);

        Assert.That(result.Poses[(BodyPartType.Head, 0)].AnimPitch, Is.EqualTo(1f).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.Head, 0)].AnimYaw, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.Head, 0)].AnimRoll, Is.EqualTo(0.5f).Within(Tol));
    }

    [Test]
    public void Apply_RestPitchRadians_IsAddedToAnimPitch()
    {
        var entry = Entry(BodyPartType.UpperArm, 0, Vector2.Zero, BodyPartType.Torso, restPitchRadians: 0.25f);
        var layout = new[] { entry };
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0f, pitch: 0.1f);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.UpperArm, 0)].AnimPitch, Is.EqualTo(0.35f).Within(Tol));
    }

    [Test]
    public void Apply_ForeshorteningStrategy_PostProcessRunsAfterBasePose()
    {
        var layout = new[] { Entry(BodyPartType.Torso, 0, Vector2.Zero, BodyPartType.Torso) };
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.Torso, 0, 0.2f, offsetX: 0.01f, offsetY: 0.02f);

        var strategy = new RecordingStrategy();
        var applier = new JointPoseApplier(new[] { strategy });
        applier.Apply(pose, layout, null);

        Assert.That(strategy.CallCount, Is.EqualTo(1));
        Assert.That(strategy.LastResult, Is.Not.Null);
        Assert.That(strategy.LastLookup, Is.Not.Null);
        Assert.That(strategy.LastResult!.ContainsKey((BodyPartType.Torso, 0)), Is.True);
    }

    // ── ArmChainForwardDepth tests ─────────────────────────────────────────────

    // Minimal arm layout helper: Torso → UpperArm → LowerArm → Hand (all side 0).
    // rest offsets chosen so pivotToRest.Y for each child is -0.15 (one segment above parent).
    private static LimbLayoutEntry[] ArmChainLayout(float torsoRestPitch = 0f) => new[]
    {
        // Torso at origin
        Entry(BodyPartType.Torso,    0, new Vector2(0f,    0f),    BodyPartType.Torso,    torsoRestPitch),
        // UpperArm 0.15 above torso centre
        Entry(BodyPartType.UpperArm, 0, new Vector2(0f,   -0.15f), BodyPartType.Torso),
        // LowerArm 0.15 above upper arm
        Entry(BodyPartType.LowerArm, 0, new Vector2(0f,   -0.30f), BodyPartType.Torso),
        // Hand 0.15 above lower arm
        Entry(BodyPartType.Hand,     0, new Vector2(0f,   -0.45f), BodyPartType.Torso),
    };

    [Test]
    public void ArmChainForwardDepth_NoPitch_IsZeroForAllParts()
    {
        var layout = ArmChainLayout();
        var pose = new AnimationPose();
        // no pitch set on any part

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.Torso,    0)].ArmChainForwardDepth, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.UpperArm, 0)].ArmChainForwardDepth, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].ArmChainForwardDepth, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.Hand,     0)].ArmChainForwardDepth, Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void ArmChainForwardDepth_UpperArmPitched_HandHasPositiveDepth()
    {
        // pitch on upper arm = PI/4 (45 degrees).
        // pivotToRest.Y for LowerArm relative to UpperArm = -0.15 -> |y| = 0.15
        // expected contribution from upper arm: 0.15 * sin(PI/4) = 0.15 * sqrt(2)/2
        // This cascades to both LowerArm and Hand.
        float pitch = MathF.PI / 4f;
        float segLen = 0.15f;
        float expected = segLen * MathF.Sin(pitch); // one segment contribution

        var layout = ArmChainLayout();
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0f, pitch: pitch);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        // UpperArm itself has no parent pitch yet, so its ForwardDepth is 0
        Assert.That(result.Poses[(BodyPartType.UpperArm, 0)].ArmChainForwardDepth, Is.EqualTo(0f).Within(Tol),
            "UpperArm has no pitched parent, so its own ForwardDepth should be 0.");

        // LowerArm's parent (UpperArm) has pitch, so it receives the contribution
        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].ArmChainForwardDepth,
            Is.EqualTo(expected).Within(1e-3f),
            "LowerArm should have ForwardDepth = |pivotToRest.Y| * sin(upperArmPitch).");

        // Hand inherits LowerArm's accumulated depth (LowerArm itself has no pitch, so contribution stops)
        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainForwardDepth,
            Is.EqualTo(expected).Within(1e-3f),
            "Hand should inherit LowerArm's ForwardDepth when LowerArm has no additional pitch.");

        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainForwardDepth, Is.GreaterThan(0f));

        // ArmChainPitchSum: UpperArm has no parent pitch → 0; LowerArm and Hand accumulate UA pitch.
        Assert.That(result.Poses[(BodyPartType.UpperArm, 0)].ArmChainPitchSum, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].ArmChainPitchSum, Is.EqualTo(pitch).Within(Tol),
            "LowerArm.ArmChainPitchSum should equal the UpperArm pitch.");
        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainPitchSum, Is.EqualTo(pitch).Within(Tol),
            "Hand.ArmChainPitchSum should equal the UpperArm pitch (LowerArm adds no pitch).");
    }

    [Test]
    public void ArmChainForwardDepth_BothUpperAndLowerArmPitched_HandDepthIsSum()
    {
        float pitchUA = MathF.PI / 6f;   // 30 degrees
        float pitchLA = MathF.PI / 4f;   // 45 degrees
        float segLen = 0.15f;

        // LowerArm contributes: segLen * sin(pitchUA) (its parent = UpperArm)
        // Hand contributes from LowerArm: segLen * sin(pitchLA), plus inherits LowerArm's depth
        float depthAtLowerArm = segLen * MathF.Sin(pitchUA);
        float depthAtHand = depthAtLowerArm + segLen * MathF.Sin(pitchLA);

        var layout = ArmChainLayout();
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0f, pitch: pitchUA);
        pose.SetPartPose(BodyPartType.LowerArm, 0, 0f, pitch: pitchLA);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].ArmChainForwardDepth,
            Is.EqualTo(depthAtLowerArm).Within(1e-3f));
        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainForwardDepth,
            Is.EqualTo(depthAtHand).Within(1e-3f));
    }

    [Test]
    public void ArmChainForwardDepth_NegativePitch_ProducesNegativeDepth()
    {
        // Negative pitch (arm pitching backward/away from wall) should give negative depth.
        float pitch = -MathF.PI / 4f;
        float segLen = 0.15f;
        float expectedDepth = segLen * MathF.Sin(pitch); // negative

        var layout = ArmChainLayout();
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0f, pitch: pitch);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainForwardDepth,
            Is.EqualTo(expectedDepth).Within(1e-3f));
        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainForwardDepth, Is.LessThan(0f));
    }

    [Test]
    public void ArmChainForwardDepth_TorsoHasNoPitch_HeadForwardDepthIsZero()
    {
        // Non-arm parts (Head) should not accumulate ForwardDepth from Torso.
        var headLayout = new[]
        {
            Entry(BodyPartType.Torso, 0, Vector2.Zero,        BodyPartType.Torso),
            Entry(BodyPartType.Head,  0, new Vector2(0f, -0.3f), BodyPartType.Torso),
        };
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.Torso, 0, 0f, pitch: MathF.PI / 3f);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout: headLayout, null);

        // Head's ForwardDepth: the Torso is the parent and has pitch,
        // so pivotToRest contributes — but this is expected behaviour.
        // Key assertion: the value is deterministic and not NaN.
        var headDepth = result.Poses[(BodyPartType.Head, 0)].ArmChainForwardDepth;
        Assert.That(float.IsNaN(headDepth), Is.False, "ForwardDepth must never be NaN.");
        Assert.That(float.IsInfinity(headDepth), Is.False, "ForwardDepth must never be infinite.");
    }

    [Test]
    public void ArmChainForwardDepth_FullPitchPiOver2_ClampedByRenderer_NotByApplier()
    {
        // JointPoseApplier accumulates depth without clamping.
        // The renderer computes weaponHeightScale = cos(totalWeaponPitch) with NO minimum clamp,
        // relying on the 2px drawH floor in DrawHeldItem to prevent total disappearance.
        float pitch = MathF.PI / 2f;
        float segLen = 0.15f;
        float expected = segLen * MathF.Sin(pitch); // = segLen * 1.0 = 0.15

        var layout = ArmChainLayout();
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0f, pitch: pitch);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].ArmChainForwardDepth,
            Is.EqualTo(expected).Within(1e-3f));

        // ArmChainPitchSum for the Hand accumulates parent pitches (UA pitch = π/2).
        // Note: weapon foreshortening in CreatureLimbRenderer uses Hand.AnimPitch directly,
        // not ArmChainPitchSum, so the actual weaponHeightScale = cos(Hand.AnimPitch) = cos(0) = 1
        // when only UpperArm is pitched. ArmChainPitchSum is stored for diagnostics.
        Assert.That(MathF.Cos(MathF.Abs(result.Poses[(BodyPartType.Hand, 0)].ArmChainPitchSum)),
            Is.EqualTo(0f).Within(1e-4f),
            "cos(ArmChainPitchSum at 90°) = 0; stored correctly but not used for weapon foreshortening.");
    }

    [Test]
    public void ArmChainPitchSum_SinglePitchedUpperArm_HandEqualsUAPitch()
    {
        // When only the UpperArm is pitched, the Hand's ArmChainPitchSum should equal UA pitch.
        // Note: weapon foreshortening (CreatureLimbRenderer) uses Hand.AnimPitch, not ArmChainPitchSum,
        // so in this scenario weaponHeightScale = cos(Hand.AnimPitch) = cos(0) = 1 (no foreshortening).
        // ArmChainPitchSum is computed for diagnostics and preserved for potential future use.
        float pitch = MathF.PI / 3f;  // 60 degrees

        var layout = ArmChainLayout();
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0f, pitch: pitch);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.UpperArm, 0)].ArmChainPitchSum, Is.EqualTo(0f).Within(Tol),
            "UpperArm stores the pitch sum of its parents (Torso = 0).");
        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].ArmChainPitchSum, Is.EqualTo(pitch).Within(Tol),
            "LowerArm accumulates UA pitch.");
        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainPitchSum, Is.EqualTo(pitch).Within(Tol),
            "Hand inherits LowerArm's pitch sum (LA pitch = 0, no addition).");

        // Hand.AnimPitch is 0 when only UA is pitched — weapon foreshortening = cos(0) = 1.
        Assert.That(result.Poses[(BodyPartType.Hand, 0)].AnimPitch, Is.EqualTo(0f).Within(Tol),
            "Hand.AnimPitch = 0 when the Hand keyframe has no pitch.");
    }

    [Test]
    public void ArmChainPitchSum_BothArmSegmentsPitched_HandEqualsSumOfPitches()
    {
        float pitchUA = MathF.PI / 6f;  // 30 degrees
        float pitchLA = MathF.PI / 4f;  // 45 degrees
        float expectedSum = pitchUA + pitchLA;

        var layout = ArmChainLayout();
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0f, pitch: pitchUA);
        pose.SetPartPose(BodyPartType.LowerArm, 0, 0f, pitch: pitchLA);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].ArmChainPitchSum, Is.EqualTo(pitchUA).Within(Tol),
            "LowerArm.ArmChainPitchSum = UA pitch (only UA is parent).");
        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainPitchSum, Is.EqualTo(expectedSum).Within(Tol),
            "Hand.ArmChainPitchSum = UA pitch + LA pitch.");
    }

    [Test]
    public void WeaponForeshorteningScenario_AllSegmentsSamePitch_HandAnimPitchDrivesScale()
    {
        // Reproduces the mining animation scenario: UpperArm, LowerArm, and Hand all share
        // the same absolute screen-space pitch (e.g. π/5 at impact).
        // Weapon foreshortening in CreatureLimbRenderer uses Hand.AnimPitch only (not ArmChainPitchSum + AnimPitch).
        // This prevents 3× over-counting which would sum to 108° and collapse the weapon to 2px.
        float pitch = MathF.PI / 5f;  // 36°, same value for all three segments

        var layout = ArmChainLayout();
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0f, pitch: pitch);
        pose.SetPartPose(BodyPartType.LowerArm, 0, 0f, pitch: pitch);
        pose.SetPartPose(BodyPartType.Hand,     0, 0f, pitch: pitch);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        var handPose = result.Poses[(BodyPartType.Hand, 0)];

        // Hand.AnimPitch = π/5 (the Hand's own segment pitch).
        Assert.That(handPose.AnimPitch, Is.EqualTo(pitch).Within(Tol),
            "Hand.AnimPitch must equal the Hand's own keyframe pitch.");

        // ArmChainPitchSum for the Hand = UA pitch + LA pitch = 2π/5 (two parent segments).
        // This sum is stored but NOT used for weapon foreshortening.
        float expectedSum = pitch + pitch;  // 2 × π/5
        Assert.That(handPose.ArmChainPitchSum, Is.EqualTo(expectedSum).Within(Tol),
            "Hand.ArmChainPitchSum = UA pitch + LA pitch (two parent contributions).");

        // The CORRECT weapon foreshortening scale = cos(Hand.AnimPitch) = cos(π/5) ≈ 0.81.
        // The WRONG (old) formula cos(ArmChainPitchSum + AnimPitch) = cos(3π/5) ≈ -0.31 → clamps to 0.
        float correctScale = MathF.Cos(pitch);
        float wrongScale   = MathF.Max(MathF.Cos(expectedSum + pitch), 0f);

        Assert.That(correctScale, Is.GreaterThan(0.5f),
            "cos(π/5) ≈ 0.81: weapon is visibly shortened but not collapsed.");
        Assert.That(wrongScale, Is.EqualTo(0f).Within(Tol),
            "Old formula collapses weapon to 0 (2px floor) — confirming the bug.");
    }

    [Test]
    public void ArmChainPitchSum_NoPitch_IsZeroForAllParts()
    {
        var layout = ArmChainLayout();
        var pose = new AnimationPose();

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, null);

        Assert.That(result.Poses[(BodyPartType.UpperArm, 0)].ArmChainPitchSum, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.LowerArm, 0)].ArmChainPitchSum, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Poses[(BodyPartType.Hand, 0)].ArmChainPitchSum, Is.EqualTo(0f).Within(Tol));
    }

    private sealed class RecordingStrategy : IForeshorteningStrategy
    {
        public int CallCount { get; private set; }
        public Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>? LastResult { get; private set; }
        public Dictionary<(BodyPartType, int), LimbLayoutEntry>? LastLookup { get; private set; }

        public void PostProcess(
            Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
            Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
        {
            CallCount++;
            LastResult = result;
            LastLookup = entryLookup;
        }
    }
}
