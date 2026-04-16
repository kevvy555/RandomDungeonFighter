using System;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using static RandomDungeonFighter.CoreGameEngine.Animation.AnimationEventId;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>
/// Generates a walk-cycle animation clip for any creature layout.
/// Arms counter-swing legs, tails sway, wings optionally flap,
/// multi-limb creatures stagger their phases automatically.
/// </summary>
public sealed class WalkClipFactory : IAnimationClipFactory
{
    // ── Tuning constants ────────────────────────────────────────────────
    private const float StepDuration = 0.5f;                      // One step
    private const float FullCycleDuration = StepDuration * 2f;    // Left + right
    private const float ArmSwingRad = MathF.PI / 12f;             // 15 deg
    private const float LegSwingRad = MathF.PI / 18f;             // 10 deg
    private const float BodyTwistRad = MathF.PI / 60f;            // 3 deg
    private const float TailSwayRad = MathF.PI / 22.5f;           // 8 deg
    private const float WingFlapRad = MathF.PI / 9f;              // 20 deg
    private const float LowerLimbDamp = 0.5f;
    private const float ExtremityDamp = 0.3f;
    private const float ArmStride = 0.05f;
    private const float LegStride = 0.08f;

    // Pitch amplitudes (foreshortening during forward/back swing)
    private const float LegPitchRad = MathF.PI / 12f;             // ~15 deg

    public AnimationClip Create(CreatureAnimationContext ctx)
    {
        var clip = new AnimationClip
        {
            ClipId = "walk",
            DurationSeconds = FullCycleDuration,
            IsLooping = true
        };

        // Torso subtle twist
        AddTwistTrack(clip, BodyPartType.Torso, 0, BodyTwistRad * 0.5f);

        // Head follows torso twist gently
        for (int h = 0; h < ctx.HeadCount; h++)
            AddTwistTrack(clip, BodyPartType.Head, h, BodyTwistRad * 0.3f);

        // Legs
        for (int i = 0; i < ctx.LegCount; i++)
        {
            float phase = LegPhase(i);
            float sign = (i % 2 == 0) ? 1f : -1f;

            AddSwingTrack(clip, BodyPartType.UpperLeg, i, LegSwingRad * sign, LegStride * sign, phase, LegPitchRad * sign);
            AddSwingTrack(clip, BodyPartType.LowerLeg, i, LegSwingRad * LowerLimbDamp * sign, LegStride * LowerLimbDamp * sign, phase, LegPitchRad * LowerLimbDamp * 1.3f * sign);
            AddSwingTrack(clip, BodyPartType.Foot, i, LegSwingRad * ExtremityDamp * sign, LegStride * ExtremityDamp * sign, phase, LegPitchRad * ExtremityDamp * sign);
            AddSwingTrack(clip, BodyPartType.Toe, i, LegSwingRad * ExtremityDamp * sign, LegStride * ExtremityDamp * sign, phase, LegPitchRad * ExtremityDamp * sign);
        }

        // Arms counter-swing (opposite phase to legs on the same side)
        for (int i = 0; i < ctx.ArmCount; i++)
        {
            float sign = (i % 2 == 0) ? -1f : 1f; // Counter to same-side leg
            float phase = LegPhase(i);

            AddSwingTrack(clip, BodyPartType.UpperArm, i, ArmSwingRad * sign, ArmStride * sign, phase);
            AddSwingTrack(clip, BodyPartType.LowerArm, i, ArmSwingRad * LowerLimbDamp * sign, ArmStride * LowerLimbDamp * sign, phase);
            AddSwingTrack(clip, BodyPartType.Hand, i, ArmSwingRad * ExtremityDamp * sign, ArmStride * ExtremityDamp * sign, phase);
            AddSwingTrack(clip, BodyPartType.Finger, i, ArmSwingRad * ExtremityDamp * sign, ArmStride * ExtremityDamp * sign, phase);
        }

        // Tail sway (opposite phase to body twist)
        for (int t = 0; t < ctx.TailCount; t++)
            AddSwingTrack(clip, BodyPartType.Tail, t, -TailSwayRad, 0f, 0f);

        // Wings — double-speed flap
        for (int w = 0; w < ctx.WingCount; w++)
        {
            float sign = (w % 2 == 0) ? 1f : -1f;
            AddWingFlapTrack(clip, w, WingFlapRad * sign);
        }

        // Footstep events
        clip.AddEvent(new AnimationEvent { EventId = Footstep, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Footstep, TimeSeconds = StepDuration });

        return clip;
    }

    // ── Helper: adds a 4-keyframe sine-like swing track ──────────────────

    private static void AddSwingTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float amplitudeRad, float amplitudeOffset, float phaseShift, float amplitudePitch = 0f)
    {
        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        // 4-keyframe sine approximation over the full cycle
        float q = FullCycleDuration / 4f;

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = 0f,
            RotationRadians = 0f, OffsetY = 0f, PitchRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = q,
            RotationRadians = amplitudeRad, OffsetY = amplitudeOffset, PitchRadians = amplitudePitch
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = q * 2f,
            RotationRadians = 0f, OffsetY = 0f, PitchRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = q * 3f,
            RotationRadians = -amplitudeRad, OffsetY = -amplitudeOffset, PitchRadians = -amplitudePitch
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = FullCycleDuration,
            RotationRadians = 0f, OffsetY = 0f, PitchRadians = 0f
        });

        clip.AddTrack(track);
    }

    private static void AddTwistTrack(AnimationClip clip, BodyPartType partType, int sideIndex, float amplitude)
    {
        AddSwingTrack(clip, partType, sideIndex, amplitude, 0f, 0f);
    }

    private static void AddWingFlapTrack(AnimationClip clip, int sideIndex, float amplitude)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Wing, SideIndex = sideIndex };

        // Double-speed: 2 full flaps per walk cycle
        float halfPeriod = FullCycleDuration / 4f;

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = 0f, RotationRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = halfPeriod, RotationRadians = amplitude
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = halfPeriod * 2f, RotationRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = halfPeriod * 3f, RotationRadians = -amplitude
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = FullCycleDuration, RotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    /// <summary>
    /// Staggers leg phases for multi-legged creatures.
    /// Pair 0 (sides 0,1) has phase 0; pair 1 (sides 2,3) shifts by PI/6, etc.
    /// </summary>
    private static float LegPhase(int sideIndex)
    {
        return (sideIndex / 2) * MathF.PI / 6f;
    }
}
