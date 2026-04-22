using System;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>
/// Generates a subtle idle-breathing animation clip.
/// Very small rotations to prevent the creature from looking completely static.
/// </summary>
public sealed class IdleClipFactory : IAnimationClipFactory
{
    private const float Duration = 2.0f;
    private const float HeadBobRad = MathF.PI / 90f;      // ~2 deg
    private const float TorsoSwayRad = MathF.PI / 180f;   // ~1 deg
    private const float ArmSwayRad = MathF.PI / 120f;     // ~1.5 deg
    private const float TailIdleRad = MathF.PI / 60f;     // ~3 deg

    public AnimationClip Create(CreatureAnimationContext ctx)
    {
        var clip = new AnimationClip
        {
            ClipId = "idle",
            DurationSeconds = Duration,
            IsLooping = true
        };

        // Torso micro-sway
        AddBreathTrack(clip, BodyPartType.Torso, 0, TorsoSwayRad);

        // Head bob
        for (int h = 0; h < ctx.HeadCount; h++)
            AddBreathTrack(clip, BodyPartType.Head, h, HeadBobRad);

        // Arms hang with micro-sway (full chain) — elevation model handles foreshortening
        for (int i = 0; i < ctx.ArmCount; i++)
        {
            float sign = (i % 2 == 0) ? 1f : -1f;
            AddBreathTrack(clip, BodyPartType.UpperArm, i, ArmSwayRad * sign);
            AddBreathTrack(clip, BodyPartType.LowerArm, i, ArmSwayRad * 0.6f * sign);
            AddBreathTrack(clip, BodyPartType.Hand,     i, ArmSwayRad * 0.3f * sign);
            AddBreathTrack(clip, BodyPartType.Finger,   i, ArmSwayRad * 0.15f * sign);
        }

        // Tail gentle sway
        for (int t = 0; t < ctx.TailCount; t++)
            AddBreathTrack(clip, BodyPartType.Tail, t, TailIdleRad);

        return clip;
    }

    private static void AddBreathTrack(AnimationClip clip, BodyPartType partType, int sideIndex, float amplitude, float pitchAmplitude = 0f)
    {
        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };
        float q = Duration / 4f;

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = 0f, PlaneRotationRadians = 0f, ForeshorteningPitchRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = q, PlaneRotationRadians = amplitude, ForeshorteningPitchRadians = pitchAmplitude
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = q * 2f, PlaneRotationRadians = 0f, ForeshorteningPitchRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = q * 3f, PlaneRotationRadians = -amplitude, ForeshorteningPitchRadians = -pitchAmplitude
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = Duration, PlaneRotationRadians = 0f, ForeshorteningPitchRadians = 0f
        });

        clip.AddTrack(track);
    }
}
