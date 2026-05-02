using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>Built-in attack motion script catalog.</summary>
public static class AttackMotionScripts
{
    /// <summary>
    /// Shared reach/contact tuning for all built-in melee scripts. Forward vs side vs whirl only changes
    /// <see cref="MeleeSwingShape"/> (long-axis and pose), not band thickness or reach scale.
    /// </summary>
    private static readonly MeleeShapeGeometry StandardMeleeContact = new(0.85, 90f, 0.55f, 0.10f);

    public static readonly AttackMotionScript Forward = new()
    {
        AttackId = AttackId.Forward,
        ClipShapeSuffix = "forward",
        Phases = new[]
        {
            new AttackMotionPhase(
                PhaseId: "active",
                DurationFraction: 1f,
                MotionStart: new MotionDelta(0f, 0f, 0f),
                MotionEnd: new MotionDelta(0f, 0f, 0f),
                PostureStart: PostureModifier.Neutral,
                PostureEnd: PostureModifier.Neutral,
                HeightAim: AttackHeightAim.Neutral,
                HitPolicy: HitPolicy.SingleAtPhaseMid,
                Shape: MeleeSwingShape.Forward,
                Geometry: StandardMeleeContact)
        }
    };

    public static readonly AttackMotionScript Side = new()
    {
        AttackId = AttackId.Side,
        ClipShapeSuffix = "side",
        Phases = new[]
        {
            new AttackMotionPhase(
                PhaseId: "active",
                DurationFraction: 1f,
                MotionStart: new MotionDelta(0f, 0f, 0f),
                MotionEnd: new MotionDelta(0f, 0f, 0f),
                PostureStart: PostureModifier.Neutral,
                PostureEnd: PostureModifier.Neutral,
                HeightAim: AttackHeightAim.Neutral,
                HitPolicy: HitPolicy.SingleAtPhaseMid,
                Shape: MeleeSwingShape.Side,
                Geometry: StandardMeleeContact)
        }
    };

    /// <summary>extend / spin / recover fractions match normalized whirl clip layout.</summary>
    public static readonly AttackMotionScript Whirl = new()
    {
        AttackId = AttackId.Whirl,
        ClipShapeSuffix = "whirl",
        Phases = new[]
        {
            new AttackMotionPhase(
                PhaseId: "extend",
                DurationFraction: 0.18f,
                MotionStart: new MotionDelta(0f, 0f, 0f),
                MotionEnd: new MotionDelta(0f, 0f, 0f),
                PostureStart: PostureModifier.Neutral,
                PostureEnd: PostureModifier.Neutral,
                HeightAim: AttackHeightAim.Neutral,
                HitPolicy: HitPolicy.None,
                Shape: MeleeSwingShape.Whirl,
                Geometry: StandardMeleeContact),
            new AttackMotionPhase(
                PhaseId: "spin",
                DurationFraction: 0.60f,
                MotionStart: new MotionDelta(0f, 0f, 0f),
                MotionEnd: new MotionDelta(0f, 0f, MathF.PI * 2f),
                PostureStart: PostureModifier.Neutral,
                PostureEnd: PostureModifier.Neutral,
                HeightAim: AttackHeightAim.Neutral,
                HitPolicy: HitPolicy.ContinuousOncePerTarget,
                Shape: MeleeSwingShape.Whirl,
                Geometry: StandardMeleeContact),
            new AttackMotionPhase(
                PhaseId: "recover",
                DurationFraction: 0.22f,
                MotionStart: new MotionDelta(0f, 0f, MathF.PI * 2f),
                MotionEnd: new MotionDelta(0f, 0f, 0f),
                PostureStart: PostureModifier.Neutral,
                PostureEnd: PostureModifier.Neutral,
                HeightAim: AttackHeightAim.Neutral,
                HitPolicy: HitPolicy.None,
                Shape: MeleeSwingShape.Whirl,
                Geometry: StandardMeleeContact)
        }
    };

    public static AttackMotionScript Get(AttackId id) =>
        id switch
        {
            AttackId.Forward => Forward,
            AttackId.Side => Side,
            AttackId.Whirl => Whirl,
            _ => Forward
        };

}
