using System;
using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class LimbInspectorRuntimeStateTest
{
    // ------------------------------------------------------------------ helpers
    private static BodyPartComponent MakePart(BodyPartType type, int sideIndex = 0, bool isOrgan = false)
    {
        var p = new BodyPartComponent(
            new EntityId(Guid.NewGuid()),
            new DefinitionId("test"),
            type,
            width: 1, height: 1, depth: 1)
        {
            SideIndex = sideIndex
        };

        if (isOrgan)
            p.ParentBodyPartId = Guid.NewGuid();

        return p;
    }

    private static List<BodyPartComponent> MakeParts(BodyPartType type, int sideIndex = 0)
        => [MakePart(type, sideIndex)];

    // ------------------------------------------------------------------ StepPitch
    [Test]
    public void StepPitch_PartAlreadyInPose_AccumulatesPitch()
    {
        var state = new LimbInspectorRuntimeState();
        var pose  = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperLeg, 0, rotation: 0f, pitch: 0.1f);

        state.StepPitch(BodyPartType.UpperLeg, MakeParts(BodyPartType.UpperLeg), +1);
        state.ApplyToPose(pose);

        pose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var pp);
        Assert.That(pp.PitchRadians, Is.EqualTo(0.1f + LimbInspectorRuntimeState.StepRadians).Within(1e-6f));
    }

    /// <summary>
    /// Regression: when the current animation has no entry for a part (e.g. UpperLeg
    /// in an idle clip that doesn't animate legs), ApplyToPose previously skipped
    /// the part, silently discarding the inspector pitch.  After the fix the pose
    /// entry must be created with just the inspector delta.
    /// </summary>
    [Test]
    public void StepPitch_PartNotInPose_CreatesPoseEntryWithDelta()
    {
        var state = new LimbInspectorRuntimeState();
        var pose  = new AnimationPose(); // UpperLeg has NO entry

        state.StepPitch(BodyPartType.UpperLeg, MakeParts(BodyPartType.UpperLeg), +1);
        state.ApplyToPose(pose);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var pp), Is.True,
            "ApplyToPose must create a pose entry even when the part was missing.");
        Assert.That(pp.PitchRadians, Is.EqualTo(LimbInspectorRuntimeState.StepRadians).Within(1e-6f));
    }

    [Test]
    public void StepPitch_NegativeSign_DecrementsPitch()
    {
        var state = new LimbInspectorRuntimeState();
        var pose  = new AnimationPose();

        state.StepPitch(BodyPartType.UpperLeg, MakeParts(BodyPartType.UpperLeg), -1);
        state.ApplyToPose(pose);

        pose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var pp);
        Assert.That(pp.PitchRadians, Is.EqualTo(-LimbInspectorRuntimeState.StepRadians).Within(1e-6f));
    }

    // ------------------------------------------------------------------ StepRotation
    [Test]
    public void StepRotation_PartNotInPose_CreatesPoseEntryWithDelta()
    {
        var state = new LimbInspectorRuntimeState();
        var pose  = new AnimationPose();

        state.StepRotation(BodyPartType.UpperArm, MakeParts(BodyPartType.UpperArm), +1);
        state.ApplyToPose(pose);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, 0, out var pp), Is.True);
        Assert.That(pp.RotationRadians, Is.EqualTo(LimbInspectorRuntimeState.StepRadians).Within(1e-6f));
    }

    // ------------------------------------------------------------------ StepRoll
    [Test]
    public void StepRoll_PartNotInPose_CreatesPoseEntryWithDelta()
    {
        var state = new LimbInspectorRuntimeState();
        var pose  = new AnimationPose();

        state.StepRoll(BodyPartType.Head, MakeParts(BodyPartType.Head), +1);
        state.ApplyToPose(pose);

        Assert.That(pose.TryGetPartPose(BodyPartType.Head, 0, out var pp), Is.True);
        Assert.That(pp.RollRadians, Is.EqualTo(LimbInspectorRuntimeState.StepRadians).Within(1e-6f));
    }

    // ------------------------------------------------------------------ ResetSelected
    [Test]
    public void ResetSelected_ClearsPitchForType()
    {
        var state = new LimbInspectorRuntimeState();
        var pose  = new AnimationPose();
        var parts = MakeParts(BodyPartType.UpperLeg);

        state.StepPitch(BodyPartType.UpperLeg, parts, +1);
        state.ResetSelected(BodyPartType.UpperLeg);
        state.ApplyToPose(pose);

        // After reset, no entry should be written for UpperLeg
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 0, out _), Is.False);
    }

    // ------------------------------------------------------------------ Organ guard
    [Test]
    public void StepPitch_OrganType_IsIgnored()
    {
        var state = new LimbInspectorRuntimeState();
        var pose  = new AnimationPose();

        var organPart = MakePart(BodyPartType.Brain, sideIndex: 0, isOrgan: true);

        state.StepPitch(BodyPartType.Brain, [organPart], +1);
        state.ApplyToPose(pose);

        Assert.That(state.Offsets, Is.Empty, "Organ types must not accumulate inspector offsets.");
    }
}
