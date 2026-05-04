using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using static RandomDungeonFighter.CoreGameEngine.Animation.AnimationEventId;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>
/// Generates a weapon-swing animation clip. The swing arc, duration, and
/// participating body parts adapt to the current <see cref="GripStyle"/>,
/// <see cref="AttackId"/>, and the number of arms on the creature.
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

    /// <summary>Forward overhead cleave is longer than the side-swing baseline.</summary>
    public const float ForwardDurationMultiplier = 1.45f;

    /// <summary>Normalized time of impact along the forward clip (0..1).</summary>
    public const float ForwardImpactPhase = 0.52f;

    /// <summary>Side horizontal sweep is shorter than forward cleave but longer than raw profile duration.</summary>
    public const float SideDurationMultiplier = 1.32f;

    /// <summary>Normalized time of impact along the side clip (0..1).</summary>
    public const float SideImpactPhase = 0.52f;

    /// <summary>Whirl is longer than forward cleave (extend + full spin + recover).</summary>
    public const float WhirlDurationMultiplier = 2.05f;

    /// <summary>Normalized whirl layout; matches Core <see cref="AttackMotionScripts"/> phase fractions.</summary>
    public const float WhirlExtendEndPhase01 = 0.18f;

    /// <summary>End of spin phase (extend + spin); recover follows.</summary>
    public const float WhirlSpinEndPhase01 = 0.78f;

    /// <summary>Primary impact cue during spin (mid-spin).</summary>
    public const float WhirlImpactPhase01 =
        WhirlExtendEndPhase01 + (WhirlSpinEndPhase01 - WhirlExtendEndPhase01) * 0.5f;

    private readonly record struct SwingProfile(float Duration, float ArcDeg, float WindupRatio);

    public AnimationClip Create(CreatureAnimationContext ctx)
    {
        if (!Profiles.TryGetValue(ctx.Grip, out var profile))
            profile = Profiles[GripStyle.OneHandMedium];

        return ctx.AttackId switch
        {
            AttackId.Forward => BuildForwardOverheadCleaveClip(ctx, profile),
            AttackId.Side => BuildSideHorizontalSweepClip(ctx, profile),
            AttackId.Whirl => BuildWhirlClip(ctx, profile),
            _ => BuildForwardOverheadCleaveClip(ctx, profile)
        };
    }

    private static AnimationClip BuildWhirlClip(CreatureAnimationContext ctx, SwingProfile profile)
    {
        float baseDuration = profile.Duration * WhirlDurationMultiplier;
        var hands = ctx.ParticipatingHandSideIndexes;

        float clipDuration = baseDuration;
        if (ctx.Grip == GripStyle.DualWield && hands.Count > 1)
            clipDuration = baseDuration + (hands.Count - 1) * profile.Duration * 0.45f;

        float impactTime = clipDuration * WhirlImpactPhase01;
        if (impactTime >= clipDuration)
            impactTime = clipDuration * WhirlImpactPhase01;

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}_whirl",
            DurationSeconds = clipDuration,
            IsLooping = false
        };

        float arcRad = MathHelper.ToRadians(profile.ArcDeg) * 1.2f;
        float sweepSign = GetPrimaryWeaponSweepSign(ctx);
        float extendEnd = clipDuration * WhirlExtendEndPhase01;
        float spinEnd = clipDuration * WhirlSpinEndPhase01;

        AddTorsoWhirlTrack(clip, clipDuration, extendEnd, spinEnd, impactTime, sweepSign);
        AddHeadWhirlTrack(clip, clipDuration, extendEnd, spinEnd, impactTime, sweepSign);

        if (ctx.Grip == GripStyle.DualWield)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                float phaseShift = i * profile.Duration * 0.45f;
                AddWhirlArmChain(clip, hands[i], baseDuration, clipDuration, extendEnd, spinEnd, impactTime, arcRad, sweepSign,
                    isSecondaryHand: i > 0, handSignFlip: i > 0 ? -1f : 1f, timePhaseShift: phaseShift,
                    lowerLagSec: 0.028f * baseDuration, handLagSec: 0.046f * baseDuration);
            }
        }
        else
        {
            foreach (var handSide in hands)
            {
                AddWhirlArmChain(clip, handSide, baseDuration, clipDuration, extendEnd, spinEnd, impactTime, arcRad, sweepSign,
                    isSecondaryHand: false, handSignFlip: 1f, timePhaseShift: 0f,
                    lowerLagSec: 0.028f * baseDuration, handLagSec: 0.046f * baseDuration);
            }
        }

        TryAddFreeArmWhirlCounterpose(clip, ctx, baseDuration, clipDuration, extendEnd, spinEnd, impactTime, arcRad, sweepSign);

        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = WhirlExtendEnd, TimeSeconds = extendEnd });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = impactTime });
        clip.AddEvent(new AnimationEvent { EventId = WhirlSpinEnd, TimeSeconds = spinEnd });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = clipDuration });

        return clip;
    }

    private static void AddTorsoWhirlTrack(
        AnimationClip clip, float T, float extendEnd, float spinEnd, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = side };

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d8 = 8f * (MathF.PI / 180f);
        float spinMid = extendEnd + (spinEnd - extendEnd) * 0.5f;

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.08f, sweepSign * -d8 * 0.35f, sweepSign * -0.012f, -0.014f, 0f, sweepSign * -d8 * 0.25f, sweepSign * -d8 * 0.3f);
        K(extendEnd * 0.95f, sweepSign * -d8 * 0.45f, sweepSign * -0.022f, -0.018f, 0f, sweepSign * -d8 * 0.35f, sweepSign * -d8 * 0.42f);
        K(extendEnd, 0f, sweepSign * -0.028f, -0.012f, 0f, sweepSign * -d8 * 0.22f, sweepSign * -d8 * 0.28f);
        K(spinMid, sweepSign * d8 * 0.25f, sweepSign * 0.015f, 0.008f, 0f, sweepSign * d8 * 0.18f, sweepSign * d8 * 0.15f);
        K(impactTime, sweepSign * d8 * 0.22f, sweepSign * 0.020f, 0.008f, 0f, sweepSign * d8 * 0.20f, sweepSign * d8 * 0.18f);
        K(spinEnd, sweepSign * d8 * 0.12f, sweepSign * 0.010f, 0.004f, 0f, sweepSign * d8 * 0.10f, sweepSign * d8 * 0.08f);
        K(T * 0.88f, sweepSign * d8 * 0.06f, sweepSign * 0.004f, 0f, 0f, sweepSign * d8 * 0.05f, sweepSign * d8 * 0.04f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddHeadWhirlTrack(
        AnimationClip clip, float T, float extendEnd, float spinEnd, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = side };
        const float f = 0.46f;
        float lag = T * 0.028f;

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d6 = 6f * (MathF.PI / 180f) * f;

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(extendEnd * 0.85f + lag, sweepSign * -d6 * 0.4f, sweepSign * -0.010f * f, -0.008f * f, 0f, sweepSign * -d6 * 0.32f, sweepSign * -d6 * 0.38f);
        K(extendEnd + lag, 0f, sweepSign * -0.012f * f, -0.006f * f, 0f, sweepSign * -d6 * 0.22f, sweepSign * -d6 * 0.28f);
        K(impactTime + lag * 0.4f, sweepSign * d6 * 0.35f, sweepSign * 0.014f * f, 0.006f * f, 0f, sweepSign * d6 * 0.28f, sweepSign * d6 * 0.24f);
        K(spinEnd + lag * 0.2f, sweepSign * d6 * 0.22f, sweepSign * 0.010f * f, 0.004f * f, 0f, sweepSign * d6 * 0.18f, sweepSign * d6 * 0.15f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddWhirlArmChain(
        AnimationClip clip, int sideIndex,
        float baseDuration, float clipDuration, float extendEnd, float spinEnd, float impactTime,
        float arcRad, float sweepSign, bool isSecondaryHand, float handSignFlip,
        float timePhaseShift, float lowerLagSec, float handLagSec)
    {
        float halfArcMag = arcRad * 0.55f * handSignFlip;
        float T = clipDuration;

        AddWhirlPartTrack(clip, BodyPartType.UpperArm, sideIndex, baseDuration, T, extendEnd, spinEnd, impactTime, halfArcMag, sweepSign,
            timePhaseShift, lagSec: 0f, isSecondaryHand);
        AddWhirlPartTrack(clip, BodyPartType.LowerArm, sideIndex, baseDuration, T, extendEnd, spinEnd, impactTime, halfArcMag * 0.68f, sweepSign,
            timePhaseShift, lagSec: lowerLagSec, isSecondaryHand);
        AddWhirlPartTrack(clip, BodyPartType.Hand, sideIndex, baseDuration, T, extendEnd, spinEnd, impactTime, halfArcMag * 0.42f, sweepSign,
            timePhaseShift, lagSec: handLagSec, isSecondaryHand);
        AddWhirlFingerTrack(clip, sideIndex, baseDuration, T, extendEnd, spinEnd, impactTime, timePhaseShift);
    }

    private static void AddWhirlPartTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float baseDuration, float clipDuration, float extendEnd, float spinEnd, float impactTime,
        float halfArcMag, float sweepSign, float timePhaseShift, float lagSec, bool isSecondaryHand)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift + lagSec, T);

        float secondaryTwist = isSecondaryHand ? sweepSign * -0.09f * Math.Abs(halfArcMag) : 0f;
        float spinRotShare = sweepSign * MathF.PI * 2f * 0.35f;

        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void Kf(float time, float rot, float ox, float oy, float pitch)
        {
            float clamped = Math.Clamp(time, 0f, T);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = clamped,
                PlaneRotationRadians = rot + secondaryTwist,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        float mag = Math.Abs(halfArcMag);
        float te = Math.Min(extendEnd + timePhaseShift * 0.5f, T);
        float ts = Math.Min(spinEnd + timePhaseShift * 0.15f, T);

        Kf(t(0f), 0f, 0f, 0f, 0f);
        Kf(t(0.06f), sweepSign * (-mag * 0.12f), sweepSign * (-0.08f * mag), -0.004f, MathF.PI / 18f);
        Kf(te * 0.92f, sweepSign * (mag * 0.72f), sweepSign * (0.26f * mag), 0.008f, MathF.PI / 12f);
        Kf(te, sweepSign * (mag * 0.88f), sweepSign * (0.30f * mag), 0.012f, MathF.PI / 10f);
        float spinMid = extendEnd + (spinEnd - extendEnd) * 0.5f;
        Kf(Math.Min(spinMid + timePhaseShift * 0.05f, ts), sweepSign * (mag * 0.55f) + spinRotShare * 0.62f,
            sweepSign * (0.22f * mag), 0.006f, MathF.PI / 11f);
        Kf(Math.Min(impactTime + lagSec * 0.2f, ts), sweepSign * (mag * 0.62f) + spinRotShare * 0.72f,
            sweepSign * (0.24f * mag), 0.008f, MathF.PI / 10.5f);
        Kf(ts, sweepSign * (mag * 0.35f) + spinRotShare * 1.05f, sweepSign * (0.14f * mag), 0.004f, MathF.PI / 12f);
        Kf(T * 0.92f, sweepSign * (mag * 0.08f), sweepSign * (0.04f * mag), 0f, MathF.PI / 16f);
        Kf(T, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddWhirlFingerTrack(
        AnimationClip clip, int sideIndex, float baseDuration, float clipDuration,
        float extendEnd, float spinEnd, float impactTime, float timePhaseShift)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift, T);

        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };
        float tWind = t(0.28f);
        float tImpactKey = Math.Min(Math.Max(impactTime + timePhaseShift * 0.12f, tWind + 1e-4f), T);
        float tSpin = Math.Min(spinEnd + timePhaseShift * 0.1f, T);

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = t(0f), PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tWind, PlaneRotationRadians = 0.28f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tImpactKey,
            PlaneRotationRadians = -0.09f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tSpin,
            PlaneRotationRadians = 0.05f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = T, PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    private static void TryAddFreeArmWhirlCounterpose(
        AnimationClip clip, CreatureAnimationContext ctx,
        float baseDuration, float clipDuration, float extendEnd, float spinEnd, float impactTime,
        float arcRad, float sweepSign)
    {
        var freeSideNullable = TryGetFreeArmSide(ctx);
        if (!freeSideNullable.HasValue)
            return;

        int freeSide = freeSideNullable.Value;
        float mag = arcRad * 0.26f;
        float oppose = -sweepSign * (freeSide % 2 == 0 ? 1f : -1f);

        float t0 = 0f;
        float tGuard = baseDuration * 0.16f;
        float tWide = extendEnd * 0.85f;
        float tStrike = impactTime;
        float tFollow = spinEnd * 0.92f;
        float tEnd = clipDuration;

        float peakRot = mag * oppose;

        AddSimpleArmCounterTrack(clip, BodyPartType.UpperArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.05f, tStrike, tFollow, tEnd,
            peakRot * 1.05f);
        AddSimpleArmCounterTrack(clip, BodyPartType.LowerArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.05f, tStrike, tFollow, tEnd,
            peakRot * 0.62f);
        AddSimpleArmCounterTrack(clip, BodyPartType.Hand, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.05f, tStrike, tFollow, tEnd,
            peakRot * 0.40f);

        AddFingerCounterTrack(clip, freeSide, t0, tWide, tStrike, tEnd);
    }

    private static AnimationClip BuildSideHorizontalSweepClip(CreatureAnimationContext ctx, SwingProfile profile)
    {
        float baseDuration = profile.Duration * SideDurationMultiplier;
        var hands = ctx.ParticipatingHandSideIndexes;

        float clipDuration = baseDuration;
        if (ctx.Grip == GripStyle.DualWield && hands.Count > 1)
            clipDuration = baseDuration + (hands.Count - 1) * profile.Duration * 0.4f;

        float impactTime = baseDuration * SideImpactPhase;
        if (impactTime >= clipDuration)
            impactTime = clipDuration * 0.52f;

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}_side",
            DurationSeconds = clipDuration,
            IsLooping = false
        };

        // Horizontal sweep: ensure ~180° arc so wind-up to follow-through reads as a full half-turn (Core facing owns strike plane).
        float profileArcRad = MathHelper.ToRadians(profile.ArcDeg) * 1.38f;
        float arcRad = MathF.Max(profileArcRad, MathF.PI);
        float sweepSign = GetPrimaryWeaponSweepSign(ctx);

        AddTorsoSideSweepTrack(clip, clipDuration, impactTime, sweepSign);
        AddHeadSideSweepTrack(clip, clipDuration, impactTime, sweepSign);

        if (ctx.Grip == GripStyle.DualWield)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                float phaseShift = i * profile.Duration * 0.4f;
                AddSideSweepArmChain(clip, hands[i], baseDuration, clipDuration, impactTime, arcRad, sweepSign,
                    isSecondaryHand: i > 0, handSignFlip: i > 0 ? -1f : 1f, timePhaseShift: phaseShift,
                    lowerLagSec: 0.026f * baseDuration, handLagSec: 0.044f * baseDuration);
            }
        }
        else
        {
            foreach (var handSide in hands)
            {
                AddSideSweepArmChain(clip, handSide, baseDuration, clipDuration, impactTime, arcRad, sweepSign,
                    isSecondaryHand: false, handSignFlip: 1f, timePhaseShift: 0f,
                    lowerLagSec: 0.026f * baseDuration, handLagSec: 0.044f * baseDuration);
            }
        }

        TryAddFreeArmSideSweepCounterpose(clip, ctx, baseDuration, clipDuration, impactTime, arcRad, sweepSign);

        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = impactTime });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = clipDuration });

        return clip;
    }

    /// <summary>
    /// +1 when primary weapon is on an odd side index (e.g. right on biped), -1 for even; drives wind-up vs sweep direction.
    /// </summary>
    private static float GetPrimaryWeaponSweepSign(CreatureAnimationContext ctx)
    {
        var hands = ctx.ParticipatingHandSideIndexes;
        if (hands.Count == 0)
            return 1f;
        return (hands[0] % 2 == 0) ? -1f : 1f;
    }

    private static void AddTorsoSideSweepTrack(AnimationClip clip, float T, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = side };

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d6 = 6f * (MathF.PI / 180f);
        float d10 = 10f * (MathF.PI / 180f);
        float d14 = 14f * (MathF.PI / 180f);

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.10f, sweepSign * -d10 * 0.55f, sweepSign * -0.020f, -0.016f, 0f, sweepSign * -d6 * 0.42f, sweepSign * -d10 * 0.48f);
        K(T * 0.28f, sweepSign * -d14 * 0.88f, sweepSign * -0.032f, -0.022f, 0f, sweepSign * -d6 * 0.58f, sweepSign * -d14 * 0.82f);
        K(T * 0.38f, sweepSign * -d14 * 1.0f, sweepSign * -0.028f, -0.018f, 0f, sweepSign * -d6 * 0.52f, sweepSign * -d14 * 0.78f);
        K(T * 0.44f, sweepSign * -d10 * 0.42f, sweepSign * -0.012f, -0.010f, 0f, sweepSign * -d6 * 0.28f, sweepSign * -d10 * 0.32f);
        K(T * 0.48f, sweepSign * -d6 * 0.18f, sweepSign * -0.004f, -0.004f, 0f, sweepSign * -d6 * 0.12f, sweepSign * -d6 * 0.15f);
        K(impactTime, sweepSign * d14 * 0.78f, sweepSign * 0.036f, 0.012f, 0f, sweepSign * d6 * 0.48f, sweepSign * d10 * 0.38f);
        K(T * 0.66f, sweepSign * d10 * 0.52f, sweepSign * 0.028f, 0.010f, 0f, sweepSign * d6 * 0.32f, sweepSign * d10 * 0.22f);
        K(T * 0.86f, sweepSign * d6 * 0.18f, sweepSign * 0.010f, 0f, 0f, sweepSign * d6 * 0.10f, sweepSign * d6 * 0.12f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddHeadSideSweepTrack(AnimationClip clip, float T, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = side };
        const float f = 0.48f;
        float lag = T * 0.035f;

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d5 = 5f * (MathF.PI / 180f) * f;
        float d9 = 9f * (MathF.PI / 180f) * f;

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.12f + lag, sweepSign * -d9 * 0.45f, sweepSign * -0.012f * f, -0.010f * f, 0f, sweepSign * -d5 * 0.35f, sweepSign * -d9 * 0.4f);
        K(T * 0.32f + lag, sweepSign * -d9 * 0.82f, sweepSign * -0.020f * f, -0.014f * f, 0f, sweepSign * -d5 * 0.48f, sweepSign * -d9 * 0.72f);
        K(T * 0.46f + lag, sweepSign * -d9 * 0.55f, sweepSign * -0.010f * f, -0.008f * f, 0f, sweepSign * -d5 * 0.28f, sweepSign * -d9 * 0.35f);
        K(impactTime + lag * 0.45f, sweepSign * d9 * 0.62f, sweepSign * 0.018f * f, 0.008f * f, 0f, sweepSign * d5 * 0.38f, sweepSign * d9 * 0.28f);
        K(T * 0.74f, sweepSign * d5 * 0.22f, sweepSign * 0.008f * f, 0f, 0f, sweepSign * d5 * 0.12f, sweepSign * d5 * 0.1f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddSideSweepArmChain(
        AnimationClip clip, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float arcRad, float sweepSign, bool isSecondaryHand, float handSignFlip,
        float timePhaseShift, float lowerLagSec, float handLagSec)
    {
        float halfArcMag = arcRad * 0.52f * handSignFlip;
        float T = clipDuration;

        AddSideSweepPartTrack(clip, BodyPartType.UpperArm, sideIndex, baseDuration, T, impactTime, halfArcMag, sweepSign,
            timePhaseShift, lagSec: 0f, isSecondaryHand);
        AddSideSweepPartTrack(clip, BodyPartType.LowerArm, sideIndex, baseDuration, T, impactTime, halfArcMag * 0.64f, sweepSign,
            timePhaseShift, lagSec: lowerLagSec, isSecondaryHand);
        AddSideSweepPartTrack(clip, BodyPartType.Hand, sideIndex, baseDuration, T, impactTime, halfArcMag * 0.40f, sweepSign,
            timePhaseShift, lagSec: handLagSec, isSecondaryHand);
        AddSideSweepFingerTrack(clip, sideIndex, baseDuration, T, impactTime, timePhaseShift);
    }

    private static void AddSideSweepPartTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float halfArcMag, float sweepSign, float timePhaseShift, float lagSec, bool isSecondaryHand)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift + lagSec, T);

        float secondaryTwist = isSecondaryHand ? sweepSign * -0.11f * Math.Abs(halfArcMag) : 0f;

        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void Kf(float time, float rot, float ox, float oy, float pitch)
        {
            float clamped = Math.Clamp(time, 0f, T);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = clamped,
                PlaneRotationRadians = rot + secondaryTwist,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        float mag = Math.Abs(halfArcMag);

        Kf(t(0f), 0f, 0f, 0f, 0f);
        Kf(t(0.07f), sweepSign * (-mag * 0.28f), sweepSign * (-0.14f * mag), -0.006f, MathF.PI / 16f);
        Kf(t(0.24f), sweepSign * (-mag * 0.72f), sweepSign * (-0.26f * mag), -0.012f, MathF.PI / 11f);
        Kf(t(0.36f), sweepSign * (-mag * 0.95f), sweepSign * (-0.30f * mag), -0.010f, MathF.PI / 9.5f);
        Kf(t(0.42f), sweepSign * (-mag * 0.62f), sweepSign * (-0.18f * mag), -0.006f, MathF.PI / 11f);
        Kf(t(0.47f), sweepSign * (mag * 0.12f), sweepSign * (0.10f * mag), -0.002f, MathF.PI / 13f);
        float strikeT = Math.Min(Math.Max(impactTime + timePhaseShift * 0.025f, t(0.47f)), T);
        Kf(strikeT, sweepSign * (mag * 0.96f), sweepSign * (0.24f * mag), 0.006f, MathF.PI / 10f);
        Kf(t(0.70f), sweepSign * (mag * 0.48f), sweepSign * (0.16f * mag), 0.010f, MathF.PI / 12f);
        Kf(t(0.86f), sweepSign * (mag * 0.12f), sweepSign * (0.04f * mag), 0.004f, MathF.PI / 16f);
        Kf(T, sweepSign * (mag * 0.03f), 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddSideSweepFingerTrack(
        AnimationClip clip, int sideIndex, float baseDuration, float clipDuration, float impactTime, float timePhaseShift)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift, T);

        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };

        float tWind = t(0.32f);
        float tImpactKey = Math.Min(Math.Max(impactTime + timePhaseShift * 0.14f, tWind + 1e-4f), T);

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = t(0f), PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tWind, PlaneRotationRadians = 0.32f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tImpactKey,
            PlaneRotationRadians = -0.11f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = T, PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    private static void TryAddFreeArmSideSweepCounterpose(
        AnimationClip clip, CreatureAnimationContext ctx,
        float baseDuration, float clipDuration, float impactTime, float arcRad, float sweepSign)
    {
        var freeSideNullable = TryGetFreeArmSide(ctx);
        if (!freeSideNullable.HasValue)
            return;

        int freeSide = freeSideNullable.Value;
        float mag = arcRad * 0.30f;
        float oppose = -sweepSign * (freeSide % 2 == 0 ? 1f : -1f);

        float t0 = 0f;
        float tGuard = baseDuration * 0.18f;
        float tWide = baseDuration * 0.34f;
        float tStrike = impactTime;
        float tFollow = baseDuration * 0.70f;
        float tEnd = clipDuration;

        float peakRot = mag * oppose;

        AddSimpleArmCounterTrack(clip, BodyPartType.UpperArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd,
            peakRot * 1.1f);
        AddSimpleArmCounterTrack(clip, BodyPartType.LowerArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd,
            peakRot * 0.65f);
        AddSimpleArmCounterTrack(clip, BodyPartType.Hand, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd,
            peakRot * 0.42f);

        AddFingerCounterTrack(clip, freeSide, t0, tWide, tStrike, tEnd);
    }

    private static AnimationClip BuildForwardOverheadCleaveClip(CreatureAnimationContext ctx, SwingProfile profile)
    {
        float baseDuration = profile.Duration * ForwardDurationMultiplier;
        var hands = ctx.ParticipatingHandSideIndexes;

        float clipDuration = baseDuration;
        if (ctx.Grip == GripStyle.DualWield && hands.Count > 1)
            clipDuration = baseDuration + (hands.Count - 1) * profile.Duration * 0.4f;

        float impactTime = baseDuration * ForwardImpactPhase;
        if (impactTime >= clipDuration)
            impactTime = clipDuration * 0.52f;

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}_forward",
            DurationSeconds = clipDuration,
            IsLooping = false
        };

        float arcRad = MathHelper.ToRadians(profile.ArcDeg) * 0.95f;

        AddTorsoForwardCleaveTrack(clip, clipDuration, impactTime);
        AddHeadForwardCleaveTrack(clip, clipDuration, impactTime);

        if (ctx.Grip == GripStyle.DualWield)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                float phaseShift = i * profile.Duration * 0.4f;
                AddForwardCleaveArmChain(clip, hands[i], baseDuration, clipDuration, impactTime, arcRad,
                    isSecondaryHand: i > 0, signFlip: i > 0 ? -1f : 1f, timePhaseShift: phaseShift,
                    lowerLagSec: 0.028f * baseDuration, handLagSec: 0.048f * baseDuration);
            }
        }
        else
        {
            foreach (var handSide in hands)
            {
                AddForwardCleaveArmChain(clip, handSide, baseDuration, clipDuration, impactTime, arcRad,
                    isSecondaryHand: false, signFlip: 1f, timePhaseShift: 0f,
                    lowerLagSec: 0.028f * baseDuration, handLagSec: 0.048f * baseDuration);
            }
        }

        TryAddFreeArmForwardCounterpose(clip, ctx, baseDuration, clipDuration, impactTime, arcRad);

        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = impactTime });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = clipDuration });

        return clip;
    }

    /// <summary>First non-participating arm side for counterbalance, if any.</summary>
    private static int? TryGetFreeArmSide(CreatureAnimationContext ctx)
    {
        if (ctx.ArmCount <= 0)
            return null;

        var busy = new HashSet<int>(ctx.ParticipatingHandSideIndexes);
        for (int s = 0; s < ctx.ArmCount; s++)
        {
            if (!busy.Contains(s))
                return s;
        }

        return null;
    }

    private static void TryAddFreeArmForwardCounterpose(
        AnimationClip clip, CreatureAnimationContext ctx,
        float baseDuration, float clipDuration, float impactTime, float arcRad)
    {
        var freeSideNullable = TryGetFreeArmSide(ctx);
        if (!freeSideNullable.HasValue)
            return;

        int freeSide = freeSideNullable.Value;

        float halfArc = arcRad * 0.35f;
        float sign = freeSide % 2 == 0 ? 1f : -1f;

        float t0 = 0f;
        float tLean = baseDuration * 0.08f;
        float tCounter = baseDuration * 0.32f;
        float tOpen = baseDuration * 0.38f;
        float tStrike = impactTime;
        float tFollow = baseDuration * 0.72f;
        float tEnd = clipDuration;

        AddSimpleArmCounterTrack(clip, BodyPartType.UpperArm, freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd,
            halfArc * sign * 0.9f);
        AddSimpleArmCounterTrack(clip, BodyPartType.LowerArm, freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd,
            halfArc * 0.55f * sign * 0.9f);
        AddSimpleArmCounterTrack(clip, BodyPartType.Hand, freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd,
            halfArc * 0.35f * sign * 0.9f);

        AddFingerCounterTrack(clip, freeSide, t0, tCounter, tStrike, tEnd);
    }

    private static void AddSimpleArmCounterTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float t0, float tLean, float tCounter, float tOpen, float tStrike, float tFollow, float tEnd,
        float peakRot)
    {
        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void K(float t, float rot, float ox, float oy, float pitch)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = Math.Clamp(t, 0f, tEnd),
                PlaneRotationRadians = rot,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        K(t0, 0f, 0f, 0f, 0f);
        K(tLean, peakRot * 0.15f, peakRot * 0.08f, -0.012f, MathF.PI / 28f);
        K(tCounter, peakRot * 0.85f, peakRot * 0.12f, -0.018f, MathF.PI / 22f);
        K(tOpen, peakRot * 0.95f, peakRot * 0.14f, -0.015f, MathF.PI / 26f);
        K(tStrike, peakRot * 0.25f, peakRot * 0.05f, 0f, MathF.PI / 36f);
        K(tFollow, peakRot * 0.12f, 0f, 0f, MathF.PI / 40f);
        K(tEnd, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddFingerCounterTrack(
        AnimationClip clip, int sideIndex,
        float t0, float tWind, float tStrike, float tEnd)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = t0, PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tWind, PlaneRotationRadians = 0.12f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tStrike, PlaneRotationRadians = -0.04f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tEnd, PlaneRotationRadians = 0f
        });
        clip.AddTrack(track);
    }

    private static void AddTorsoForwardCleaveTrack(AnimationClip clip, float T, float impactTime)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = side };

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float deg2 = 2f * (MathF.PI / 180f);
        float deg4 = 4f * (MathF.PI / 180f);
        float deg5 = 5f * (MathF.PI / 180f);

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.08f, -deg2 * 0.35f, 0f, -0.022f, 0f, 0f, deg4 * 0.6f);
        K(T * 0.28f, -deg5 * 0.45f, 0.006f, -0.028f, 0f, deg2 * 0.5f, deg5 * 0.85f);
        K(T * 0.38f, -deg5 * 0.55f, 0.010f, -0.026f, 0f, deg2 * 0.65f, deg5 * 1.1f);
        K(T * 0.44f, -deg4 * 0.35f, 0.022f, -0.018f, 0f, deg2 * 0.4f, deg4 * 0.7f);
        K(T * 0.50f, deg2 * 0.25f, 0.028f, -0.008f, 0f, deg2 * 0.2f, deg4 * 0.35f);
        K(impactTime, deg4 * 0.55f, 0.032f, 0.018f, 0f, deg2 * 0.15f, deg2 * 0.25f);
        K(T * 0.72f, deg2 * 0.35f, 0.018f, 0.012f, 0f, deg2 * 0.08f, deg2 * 0.15f);
        K(T * 0.90f, deg2 * 0.12f, 0.006f, 0f, 0f, 0f, deg2 * 0.05f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddHeadForwardCleaveTrack(AnimationClip clip, float T, float impactTime)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = side };
        const float f = 0.42f;

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float lag = T * 0.03f;
        float d2 = 2f * (MathF.PI / 180f) * f;
        float d4 = 4f * (MathF.PI / 180f) * f;

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.10f + lag, -d2 * 0.3f, 0f, -0.010f * f, 0f, 0f, d4 * 0.5f);
        K(T * 0.32f + lag, -d4 * 0.4f, 0.004f * f, -0.014f * f, 0f, d2 * 0.4f, d4 * 0.75f);
        K(T * 0.42f + lag, -d4 * 0.45f, 0.006f * f, -0.012f * f, 0f, d2 * 0.5f, d4 * 0.85f);
        K(T * 0.52f + lag, d2 * 0.35f, 0.012f * f, 0.006f * f, 0f, d2 * 0.12f, d2 * 0.2f);
        K(impactTime + lag * 0.5f, d4 * 0.45f, 0.014f * f, 0.008f * f, 0f, d2 * 0.1f, d2 * 0.15f);
        K(T * 0.78f, d2 * 0.2f, 0.005f * f, 0f, 0f, 0f, d2 * 0.06f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddForwardCleaveArmChain(
        AnimationClip clip, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float arcRad, bool isSecondaryHand, float signFlip,
        float timePhaseShift, float lowerLagSec, float handLagSec)
    {
        float halfArc = arcRad * 0.5f * signFlip;
        float T = clipDuration;

        AddForwardCleavePartTrack(clip, BodyPartType.UpperArm, sideIndex, baseDuration, T, impactTime, halfArc,
            timePhaseShift, lagSec: 0f, isSecondaryHand);
        AddForwardCleavePartTrack(clip, BodyPartType.LowerArm, sideIndex, baseDuration, T, impactTime, halfArc * 0.62f,
            timePhaseShift, lagSec: lowerLagSec, isSecondaryHand);
        AddForwardCleavePartTrack(clip, BodyPartType.Hand, sideIndex, baseDuration, T, impactTime, halfArc * 0.38f,
            timePhaseShift, lagSec: handLagSec, isSecondaryHand);
        AddForwardCleaveFingerTrack(clip, sideIndex, baseDuration, T, impactTime, timePhaseShift);
    }

    private static void AddForwardCleavePartTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float halfArc, float timePhaseShift, float lagSec, bool isSecondaryHand)
    {
        float T = clipDuration;
        float imp = impactTime;

        float t(float u) => Math.Min(u * baseDuration + timePhaseShift + lagSec, T);

        float windPeak = t(0.36f);
        float weightShift = t(0.44f);
        float driveStart = t(0.48f);
        float followThrough = t(0.70f);
        float recovery = t(0.88f);

        float secondaryTwist = isSecondaryHand ? -0.12f * halfArc : 0f;

        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void Kf(float time, float rot, float ox, float oy, float pitch)
        {
            float clamped = Math.Clamp(time, 0f, T);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = clamped,
                PlaneRotationRadians = rot + secondaryTwist,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        float raise = Math.Abs(halfArc) * 0.62f;

        Kf(t(0f), 0f, 0f, 0f, 0f);
        Kf(t(0.07f), -halfArc * 0.12f, -halfArc * 0.06f, -raise * 0.35f, MathF.PI / 5.5f);
        Kf(windPeak, -halfArc * 0.42f, -halfArc * 0.14f, -raise * 1.05f, MathF.PI / 3.2f);
        Kf(weightShift, -halfArc * 0.28f, -halfArc * 0.08f, -raise * 0.85f, MathF.PI / 3.6f);
        Kf(driveStart, halfArc * 0.08f, halfArc * 0.05f, -raise * 0.35f, MathF.PI / 5f);
        Kf(imp, halfArc * 0.98f, halfArc * 0.10f, raise * 0.22f, MathF.PI / 6.5f);
        Kf(followThrough, halfArc * 0.52f, halfArc * 0.06f, raise * 0.45f, MathF.PI / 9f);
        Kf(recovery, halfArc * 0.14f, halfArc * 0.02f, raise * 0.08f, MathF.PI / 14f);
        Kf(T, halfArc * 0.04f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddForwardCleaveFingerTrack(
        AnimationClip clip, int sideIndex, float baseDuration, float clipDuration, float impactTime, float timePhaseShift)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift, T);

        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };

        float tWind = t(0.34f);
        float tImpactKey = Math.Min(Math.Max(impactTime + timePhaseShift * 0.15f, tWind + 1e-4f), T);

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = t(0f), PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tWind, PlaneRotationRadians = 0.34f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tImpactKey,
            PlaneRotationRadians = -0.12f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = T, PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    private static class MathHelper
    {
        public static float ToRadians(float degrees) => degrees * MathF.PI / 180f;
    }
}
