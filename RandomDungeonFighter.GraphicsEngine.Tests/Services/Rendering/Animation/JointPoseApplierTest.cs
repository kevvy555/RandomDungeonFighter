using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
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
