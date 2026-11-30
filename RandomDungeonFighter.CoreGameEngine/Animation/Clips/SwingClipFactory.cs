using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using static RandomDungeonFighter.CoreGameEngine.Animation.AnimationEventId;

namespace RandomDungeonFighter.CoreGameEngine.Animation.Clips;

/// <summary>
/// Generates a weapon-swing animation clip. The swing arc, duration, and
/// participating body parts adapt to the current <see cref="GripStyle"/>
/// and the number of arms on the creature.
/// </summary>
public sealed class SwingClipFactory : IAnimationClipFactory
{
    // ── Per-grip tuning ─────────────────────────────────────────────────
    private static readonly Dictionary<GripStyle, SwingProfile> Profiles = new()
    {
        [GripStyle.OneHandLight]  = new(0.20f,  80f, 0.25f),
        [GripStyle.OneHandMedium] = new(0.25f,  90f, 0.30f),
        [GripStyle.OneHandHeavy]  = new(0.30f, 120f, 0.40f),
        [GripStyle.TwoHandLight]  = new(0.30f, 100f, 0.30f),
        [GripStyle.TwoHandHeavy]  = new(0.40f, 140f, 0.40f),
        [GripStyle.DualWield]     = new(0.25f,  80f, 0.25f),
        [GripStyle.TripleWield]   = new(0.25f,  80f, 0.25f),
    };

    private readonly record struct SwingProfile(float Duration, float ArcDeg, float WindupRatio);

    private static SwingProfile Profile(GripStyle grip) => Profiles.TryGetValue(grip,out var profile)
        ?profile:Profiles[GripStyle.OneHandMedium];

    public static (float Duration,float ImpactFraction) Timing(GripStyle grip)
    {
        var profile=Profile(grip);
        return (profile.Duration,profile.WindupRatio+.20f);
    }

    public AnimationClip Create(PortableCreatureAnimationContext ctx)
    {
        var profile=Profile(ctx.Grip);

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}",
            DurationSeconds = profile.Duration,
            IsLooping = false
        };

        float arcRad = MathHelper.ToRadians(profile.ArcDeg);
        float windupEnd = profile.Duration * profile.WindupRatio;
        float strikeEnd = profile.Duration * (profile.WindupRatio + 0.20f);

        var hands = ctx.ParticipatingHandSideIndexes;

        if (ctx.Grip == GripStyle.DualWield)
        {
            // Dual wield: stagger by half duration
            for (int i = 0; i < hands.Count; i++)
            {
                float delay = i * profile.Duration * 0.4f;
                float effectiveDuration = profile.Duration + delay;

                // Extend clip to accommodate stagger
                // For simplicity in this first version, the second hand
                // shares the same clip but with phase-shifted keyframes
                AddArmSwingTrack(clip, hands[i], arcRad, windupEnd, strikeEnd, profile.Duration, i > 0);
            }
        }
        else
        {
            // Single weapon (one or two handed)
            foreach (var handSide in hands)
            {
                AddArmSwingTrack(clip, handSide, arcRad, windupEnd, strikeEnd, profile.Duration, false);
            }
        }

        // Events
        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = strikeEnd });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = profile.Duration });

        return clip;
    }

    private static void AddArmSwingTrack(
        AnimationClip clip, int sideIndex,
        float arcRad, float windupEnd, float strikeEnd, float totalDuration,
        bool isSecondaryHand)
    {
        float halfArc = arcRad * 0.5f;
        float signFlip = isSecondaryHand ? -1f : 1f;

        // Upper arm: main swing driver
        AddPartSwingTrack(clip, BodyPartType.UpperArm, sideIndex,
            halfArc * signFlip, windupEnd, strikeEnd, totalDuration);

        // Lower arm: follows upper arm with slight extra flex at windup
        AddPartSwingTrack(clip, BodyPartType.LowerArm, sideIndex,
            halfArc * 0.6f * signFlip, windupEnd, strikeEnd, totalDuration);

        // Hand: follows lower arm, slight wrist flick at strike
        AddPartSwingTrack(clip, BodyPartType.Hand, sideIndex,
            halfArc * 0.3f * signFlip, windupEnd, strikeEnd, totalDuration);

        // Fingers: curl during windup, open at strike
        AddFingerSwingTrack(clip, sideIndex, windupEnd, strikeEnd, totalDuration);
    }

    private static void AddPartSwingTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float halfArc, float windupEnd, float strikeEnd, float totalDuration)
    {
        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        // Two-axis overhead chop: raise arm up (-OffsetY), then strike forward/down (+rotation).
        float raiseOffset = -halfArc * 0.6f; // raise upward during windup (negative Y = up in screen)

        // Pitch adds extra elevation (makes arm more visible) on top of |rotation|.
        // During windup the arm rises, during strike it's extended forward — both need visibility.
        float windupPitch = MathF.PI / 4f;    // extra 45 deg elevation during windup
        float strikePitch = MathF.PI / 6f;    // extra 30 deg elevation during strike

        // t=0: rest position
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = 0f, PlaneRotationRadians = 0f, OffsetY = 0f, ForeshorteningPitchRadians = 0f
        });

        // t=windup: arm raised up and pulled back slightly
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = windupEnd, PlaneRotationRadians = -halfArc * 0.3f, OffsetY = raiseOffset, ForeshorteningPitchRadians = windupPitch
        });

        // t=strike: arm swung forward/down past rest
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = strikeEnd, PlaneRotationRadians = halfArc, OffsetY = halfArc * 0.2f, ForeshorteningPitchRadians = strikePitch
        });

        // t=end: return toward rest with slight follow-through
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = partType, SideIndex = sideIndex,
            TimeSeconds = totalDuration, PlaneRotationRadians = halfArc * 0.1f, OffsetY = 0f, ForeshorteningPitchRadians = 0f
        });

        clip.AddTrack(track);
    }

    private static void AddFingerSwingTrack(
        AnimationClip clip, int sideIndex,
        float windupEnd, float strikeEnd, float totalDuration)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };

        // Fingers curl during windup, open at strike
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = 0f, PlaneRotationRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = windupEnd, PlaneRotationRadians = 0.3f // Curl
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = strikeEnd, PlaneRotationRadians = -0.1f // Open
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = totalDuration, PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    private static class MathHelper
    {
        public static float ToRadians(float degrees) => degrees * MathF.PI / 180f;
    }
}
